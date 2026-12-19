using System;
using System.Buffers;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace FzLib.IO
{
    public static class FileCopyHelper
    {
        public static async Task CopyDirectoryAsync(
            string sourceDirPath,
            string destinationDirPath,
            int bufferSize = 0,
            EnumerationOptions enumerationOptions = null,
            IProgress<DirectoryProcessProgress> progress = null,
            CancellationToken cancellationToken = default)
        {
            enumerationOptions ??= new EnumerationOptions()
            {
                IgnoreInaccessible = true,
                RecurseSubdirectories = true
            };

            if (!Directory.Exists(sourceDirPath))
            {
                throw new DirectoryNotFoundException($"源目录不存在: {sourceDirPath}");
            }
            if (!Directory.Exists(destinationDirPath))
            {
                Directory.CreateDirectory(destinationDirPath);
            }
            var sourceDirInfo = new DirectoryInfo(sourceDirPath);
            List<FileInfo> files = new List<FileInfo>();

            long totalBytes = 0;
            long processedBytes = 0;
            await Task.Run(() =>
            {
                foreach (var file in sourceDirInfo.EnumerateFiles("*", enumerationOptions))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    files.Add(file);
                    totalBytes += file.Length;
                }
            }, cancellationToken);
            foreach (FileInfo fileInfo in files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var sourceFilePath = fileInfo.FullName;
                var relativePath = Path.GetRelativePath(sourceDirPath, sourceFilePath);
                var destinationFilePath = Path.Combine(destinationDirPath, relativePath);
                IProgress<FileProcessProgress> fileProgress = null;
                if (progress != null)
                {
                    // 每个文件使用固定的已完成字节数，避免共享的 processedBytes 被异步回调读取时发生竞态。
                    long baseProcessedBytes = processedBytes;
                    IProgress<DirectoryProcessProgress> directoryProgress = progress;
                    fileProgress = new InlineProgress<FileProcessProgress>(p =>
                    {
                        directoryProgress.Report(new DirectoryProcessProgress
                        {
                            SourceDirPath = sourceDirPath,
                            DestinationDirPath = destinationDirPath,
                            SourceFilePath = p.SourceFilePath,
                            DestinationFilePath = p.DestinationFilePath,
                            TotalBytes = totalBytes,
                            ProcessedBytes = baseProcessedBytes + p.ProcessedBytes,
                            FileTotalBytes = p.TotalBytes,
                            FileProcessedBytes = p.ProcessedBytes
                        });
                    });
                }
                await CopyFileAsync(sourceFilePath, destinationFilePath, bufferSize, fileProgress, null, cancellationToken);
                processedBytes += fileInfo.Length;
            }
            if (progress != null)
            {
                progress.Report(new DirectoryProcessProgress
                {
                    SourceDirPath = sourceDirPath,
                    DestinationDirPath = destinationDirPath,
                    TotalBytes = totalBytes,
                    ProcessedBytes = processedBytes,
                });
            }
        }

        /// <summary>
        /// 高性能文件复制（双缓冲流水线）
        /// </summary>
        public static async Task<byte[]> CopyFileAsync(
            string sourceFilePath,
            string destinationFilePath,
            int bufferSize = 0,
            IProgress<FileProcessProgress> progress = null,
            HashAlgorithmType? hashAlgorithmType = null,
            CancellationToken cancellationToken = default)
        {
            if (!File.Exists(sourceFilePath))
            {
                throw new FileNotFoundException("源文件不存在", sourceFilePath);
            }
            if (IsSamePath(sourceFilePath, destinationFilePath))
            {
                throw new ArgumentException("源文件和目标文件不能指向同一个文件", nameof(destinationFilePath));
            }

            // 确保目标目录存在
            string directory = Path.GetDirectoryName(destinationFilePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // 动态调整缓冲区
            if (bufferSize <= 0)
            {
                var fileInfo = new FileInfo(sourceFilePath);
                bufferSize = FileIOHelper.GetOptimalBufferSize(fileInfo.Length);
            }

            // 创建双缓冲通道（容量=2）
            var bufferChannel = Channel.CreateBounded<(byte[] buffer, int bytesRead)>(
                new BoundedChannelOptions(2)
                {
                    SingleWriter = true,
                    SingleReader = true,
                    FullMode = BoundedChannelFullMode.Wait
                });

            HashAlgorithm hasher = null;
            if (hashAlgorithmType.HasValue)
            {
                hasher = FileHashHelper.CreateHashAlgorithm(hashAlgorithmType.Value);
            }

            bool destinationCreated = false;
            try
            {
                await using var sourceStream = new FileStream(
                    sourceFilePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    bufferSize,
                    FileOptions.Asynchronous | FileOptions.SequentialScan);

                await using var destinationStream = new FileStream(
                    destinationFilePath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize,
                    FileOptions.Asynchronous | FileOptions.WriteThrough);
                destinationCreated = true;

                long totalBytes = sourceStream.Length;

                using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                var readTask = FileIOHelper.ReadDataAsync(sourceStream, bufferChannel.Writer, bufferSize, linkedCts.Token);
                var writeTask = WriteDataAsync(destinationStream, bufferChannel.Reader, progress,
                    sourceFilePath, destinationFilePath, totalBytes, hasher, linkedCts.Token);

                Task firstCompleted = await Task.WhenAny(readTask, writeTask);
                if (firstCompleted.IsFaulted || firstCompleted.IsCanceled)
                {
                    linkedCts.Cancel();
                }

                try
                {
                    await Task.WhenAll(readTask, writeTask);
                }
                catch
                {
                    // 消费端失败时写端可能正阻塞在满通道上，必须取消并等它退出。
                    linkedCts.Cancel();
                    while (bufferChannel.Reader.TryRead(out var pending))
                    {
                        ArrayPool<byte>.Shared.Return(pending.buffer);
                    }
                    throw;
                }

                // 复制文件属性
                var sourceInfo = new FileInfo(sourceFilePath);
                // 目标流未关闭时设置时间会在流释放时被覆盖，必须先关闭。
                await destinationStream.DisposeAsync();
                File.SetLastWriteTimeUtc(destinationFilePath, sourceInfo.LastWriteTimeUtc);
                try
                {
                    File.SetCreationTimeUtc(destinationFilePath, sourceInfo.CreationTimeUtc);
                }
                catch { }

                return hasher?.Hash;
            }
            catch
            {
                TryDeletePartialDestination(destinationFilePath, destinationCreated);
                throw;
            }
            finally
            {
                hasher?.Dispose();
            }
        }

        private static async Task WriteDataAsync(
            FileStream destinationStream,
            ChannelReader<(byte[] buffer, int bytesRead)> reader,
            IProgress<FileProcessProgress> progress,
            string sourceFilePath,
            string destinationFilePath,
            long totalBytes,
            HashAlgorithm hasher = null,
            CancellationToken ct = default)
        {
            long totalBytesWritten = 0;

            await foreach (var (buffer, bytesRead) in reader.ReadAllAsync(ct))
            {
                try
                {
                    await destinationStream.WriteAsync(buffer.AsMemory(0, bytesRead), ct);

                    // 如果需要计算哈希，则在写入时顺便更新
                    hasher?.TransformBlock(buffer, 0, bytesRead, null, 0);

                    totalBytesWritten += bytesRead;
                    progress?.Report(new FileProcessProgress
                    {
                        SourceFilePath = sourceFilePath,
                        DestinationFilePath = destinationFilePath,
                        TotalBytes = totalBytes,
                        ProcessedBytes = totalBytesWritten
                    });
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(buffer);
                }
            }

            hasher?.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        }

        private static bool IsSamePath(string sourceFilePath, string destinationFilePath)
        {
            StringComparison comparison = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            return string.Equals(
                ResolvePath(sourceFilePath),
                ResolvePath(destinationFilePath),
                comparison);
        }

        private static string ResolvePath(string path)
        {
            string fullPath = Path.GetFullPath(path);
            string root = Path.GetPathRoot(fullPath) ?? string.Empty;
            string[] segments = fullPath[root.Length..].Split(
                new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                StringSplitOptions.RemoveEmptyEntries);
            string current = root;
            foreach (string segment in segments)
            {
                string next = Path.Combine(current, segment);
                FileSystemInfo info = Directory.Exists(next)
                    ? new DirectoryInfo(next)
                    : new FileInfo(next);
                FileSystemInfo target = info.Exists
                    ? info.ResolveLinkTarget(returnFinalTarget: true)
                    : null;
                current = target?.FullName ?? next;
            }
            return current;
        }

        private static void TryDeletePartialDestination(string destinationFilePath, bool destinationCreated)
        {
            if (!destinationCreated)
            {
                return;
            }
            try
            {
                if (File.Exists(destinationFilePath))
                {
                    File.Delete(destinationFilePath);
                }
            }
            catch
            {
                // 清理失败不能覆盖原始异常。
            }
        }

        private sealed class InlineProgress<T> : IProgress<T>
        {
            private readonly Action<T> handler;

            public InlineProgress(Action<T> handler)
            {
                this.handler = handler;
            }

            public void Report(T value)
            {
                handler(value);
            }
        }
    }
}
