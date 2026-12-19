using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using FzLib.Cryptography;
using FzLib.IO;
using Xunit;

namespace FzLib.Tests.Cryptography
{
    public class AesExtensionTests
    {
        private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(30);

        private sealed class CollectingProgress<T> : IProgress<T>
        {
            private readonly List<T> reports = new();

            public IReadOnlyList<T> Reports => reports;

            public void Report(T value)
            {
                lock (reports)
                {
                    reports.Add(value);
                }
            }
        }

        private static byte[] CreateData(int length, int seed = 20261219)
        {
            var data = new byte[length];
            new Random(seed).NextBytes(data);
            return data;
        }

        private static string NewTempDirectory()
        {
            string path = Path.Combine(Path.GetTempPath(), "FzLib.Tests." + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }

        private static void DeleteDirectory(string path)
        {
            try
            {
                foreach (string file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                }
            }
            catch
            {
            }

            try
            {
                Directory.Delete(path, true);
            }
            catch
            {
            }
        }

        private static async Task<(string SourcePath, string EncryptedPath)> CreateEncryptedFileAsync(
            string directory, byte[] plaintext, byte[] key)
        {
            string sourcePath = Path.Combine(directory, "plain-" + Guid.NewGuid().ToString("N") + ".bin");
            string encryptedPath = Path.Combine(directory, "encrypted-" + Guid.NewGuid().ToString("N") + ".bin");
            File.WriteAllBytes(sourcePath, plaintext);
            using var aes = Aes.Create();
            aes.Key = key;
            await aes.EncryptFileAsync(sourcePath, encryptedPath).WaitAsync(TestTimeout);
            return (sourcePath, encryptedPath);
        }

        private static byte[] ComputeHash(HashAlgorithmType type, byte[] data) => type switch
        {
            HashAlgorithmType.MD5 => MD5.HashData(data),
            HashAlgorithmType.SHA1 => SHA1.HashData(data),
            HashAlgorithmType.SHA256 => SHA256.HashData(data),
            HashAlgorithmType.SHA384 => SHA384.HashData(data),
            HashAlgorithmType.SHA512 => SHA512.HashData(data),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(15)]
        [InlineData(16)]
        [InlineData(17)]
        [InlineData(31)]
        [InlineData(32)]
        [InlineData(33)]
        [InlineData(255)]
        [InlineData(1000)]
        public void EncryptAndDecrypt_ByteArray_RoundTrips(int length)
        {
            using var aes = Aes.Create();
            byte[] plaintext = CreateData(length);

            byte[] encrypted = aes.Encrypt(plaintext);

            int blockSize = aes.BlockSize / 8;
            Assert.Equal(blockSize + (length / blockSize + 1) * blockSize, encrypted.Length);
            Assert.Equal(aes.IV, encrypted[..blockSize]);
            Assert.Equal(plaintext, aes.Decrypt(encrypted));
        }

        [Fact]
        public void Encrypt_NullIv_GeneratesRandomIvAndPrefixesCiphertext()
        {
            using var aes = Aes.Create();
            byte[] plaintext = CreateData(64);

            byte[] first = aes.Encrypt(plaintext);
            byte[] firstIv = aes.IV.ToArray();
            byte[] second = aes.Encrypt(plaintext);
            byte[] secondIv = aes.IV.ToArray();

            Assert.Equal(firstIv, first[..16]);
            Assert.Equal(secondIv, second[..16]);
            Assert.NotEqual(firstIv, secondIv);
            Assert.NotEqual(first, second);
            Assert.Equal(plaintext, aes.Decrypt(first));
            Assert.Equal(plaintext, aes.Decrypt(second));
        }

        [Fact]
        public void Encrypt_WithExplicitIv_ShouldRoundTrip()
        {
            using var aes = Aes.Create();
            aes.Key = CreateData(32);
            byte[] iv = CreateData(16, 7);
            byte[] plaintext = CreateData(64);

            byte[] encrypted = aes.Encrypt(plaintext, iv);

            Assert.Equal(iv, encrypted[..16]);
            Assert.Equal(plaintext, aes.Decrypt(encrypted));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(15)]
        [InlineData(17)]
        [InlineData(32)]
        public void Encrypt_InvalidIvLength_ThrowsException(int ivLength)
        {
            using var aes = Aes.Create();

            var ex = Assert.Throws<Exception>(() => aes.Encrypt(CreateData(16), new byte[ivLength]));

            Assert.Contains("16", ex.Message);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(15)]
        public void Decrypt_DataShorterThanIv_ThrowsArgumentException(int length)
        {
            using var aes = Aes.Create();

            var ex = Assert.Throws<ArgumentException>(() => aes.Decrypt(new byte[length]));

            Assert.Contains("IV", ex.Message);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(5)]
        [InlineData(15)]
        public void Decrypt_InvalidCiphertextBlockLength_ThrowsCryptographicException(int ciphertextLength)
        {
            using var aes = Aes.Create();

            Assert.Throws<CryptographicException>(() => aes.Decrypt(new byte[16 + ciphertextLength]));
        }

        [Theory]
        [InlineData(0L, 16, 16, PaddingMode.PKCS7, 32L)]
        [InlineData(1L, 16, 16, PaddingMode.PKCS7, 32L)]
        [InlineData(15L, 16, 16, PaddingMode.PKCS7, 32L)]
        [InlineData(16L, 16, 16, PaddingMode.PKCS7, 48L)]
        [InlineData(17L, 16, 16, PaddingMode.PKCS7, 48L)]
        [InlineData(0L, 16, 16, PaddingMode.None, 16L)]
        [InlineData(16L, 16, 16, PaddingMode.None, 32L)]
        [InlineData(17L, 16, 16, PaddingMode.None, 33L)]
        [InlineData(0L, 16, 16, PaddingMode.Zeros, 16L)]
        [InlineData(16L, 16, 16, PaddingMode.Zeros, 32L)]
        [InlineData(17L, 16, 16, PaddingMode.Zeros, 48L)]
        [InlineData(5L, 16, 16, PaddingMode.ANSIX923, 32L)]
        [InlineData(16L, 16, 16, PaddingMode.ANSIX923, 48L)]
        [InlineData(5L, 16, 16, PaddingMode.ISO10126, 32L)]
        [InlineData(16L, 16, 16, PaddingMode.ISO10126, 48L)]
        [InlineData(8L, 8, 0, PaddingMode.PKCS7, 16L)]
        [InlineData(0L, 8, 4, PaddingMode.PKCS7, 12L)]
        public void GetEncryptedFileSize_Static_ReturnsExpectedSize(
            long originalSize, int blockSizeBytes, int ivSizeBytes, PaddingMode padding, long expected)
        {
            Assert.Equal(expected, AesExtension.GetEncryptedFileSize(originalSize, blockSizeBytes, ivSizeBytes, padding));
        }

        [Theory]
        [InlineData((PaddingMode)123)]
        [InlineData((PaddingMode)999)]
        public void GetEncryptedFileSize_UnsupportedPadding_ThrowsNotSupportedException(PaddingMode padding)
        {
            var ex = Assert.Throws<NotSupportedException>(
                () => AesExtension.GetEncryptedFileSize(10, 16, 16, padding));

            Assert.Contains("不支持的填充模式", ex.Message);
        }

        [Fact]
        public void GetEncryptedFileSize_Instance_UsesAesSettings()
        {
            using var aes = Aes.Create();

            Assert.Equal(32, aes.GetEncryptedFileSize(0));
            Assert.Equal(48, aes.GetEncryptedFileSize(16));

            aes.Padding = PaddingMode.None;
            Assert.Equal(16, aes.GetEncryptedFileSize(0));
            Assert.Equal(32, aes.GetEncryptedFileSize(16));
            Assert.Equal(33, aes.GetEncryptedFileSize(17));

            aes.Padding = PaddingMode.Zeros;
            Assert.Equal(16, aes.GetEncryptedFileSize(0));
            Assert.Equal(32, aes.GetEncryptedFileSize(16));
            Assert.Equal(48, aes.GetEncryptedFileSize(17));
        }

        [Theory]
        [InlineData(128)]
        [InlineData(192)]
        [InlineData(256)]
        public void SetStringKey_DerivesKeyOfExpectedLength(int keySize)
        {
            using var aes = Aes.Create();
            aes.KeySize = keySize;
            byte[] salt = CreateData(16);

            Aes returned = aes.SetStringKey(salt, "P@ssw0rd", iterations: 1000);

            Assert.Same(aes, returned);
            Assert.Equal(keySize / 8, aes.Key.Length);
            Assert.Equal(
                Rfc2898DeriveBytes.Pbkdf2("P@ssw0rd", salt, 1000, HashAlgorithmName.SHA256, keySize / 8),
                aes.Key);
        }

        [Fact]
        public void SetStringKey_DependsOnSaltPasswordAndIterations()
        {
            byte[] salt1 = CreateData(16, 1);
            byte[] salt2 = CreateData(16, 2);
            using var first = Aes.Create();
            using var same = Aes.Create();
            using var otherSalt = Aes.Create();
            using var otherIterations = Aes.Create();
            using var otherPassword = Aes.Create();

            first.SetStringKey(salt1, "password", 1000);
            same.SetStringKey(salt1, "password", 1000);
            otherSalt.SetStringKey(salt2, "password", 1000);
            otherIterations.SetStringKey(salt1, "password", 1001);
            otherPassword.SetStringKey(salt1, "password2", 1000);

            Assert.Equal(first.Key, same.Key);
            Assert.NotEqual(first.Key, otherSalt.Key);
            Assert.NotEqual(first.Key, otherIterations.Key);
            Assert.NotEqual(first.Key, otherPassword.Key);
        }

        [Fact]
        public void SetStringKey_DefaultIterations_Matches100000Iterations()
        {
            using var aes = Aes.Create();
            byte[] salt = CreateData(16);

            aes.SetStringKey(salt, "password");

            Assert.Equal(
                Rfc2898DeriveBytes.Pbkdf2("password", salt, 100000, HashAlgorithmName.SHA256, 32),
                aes.Key);
        }

        [Fact]
        public void SetStringKey_EncryptAndDecrypt_RoundTrips()
        {
            byte[] salt = CreateData(16, 3);
            byte[] plaintext = CreateData(48);
            byte[] ciphertext;
            using (var encrypt = Aes.Create())
            {
                encrypt.SetStringKey(salt, "password", 1000);
                ciphertext = encrypt.Encrypt(plaintext);
            }

            using var decrypt = Aes.Create();
            decrypt.SetStringKey(salt, "password", 1000);

            Assert.Equal(plaintext, decrypt.Decrypt(ciphertext));
        }

        [Fact]
        public async Task EncryptAndDecryptFiles_RoundTrips_WithHashesAndProgress()
        {
            string directory = NewTempDirectory();
            try
            {
                byte[] key = CreateData(32);
                byte[] plaintext = CreateData(5000);
                byte[] expectedHash = SHA256.HashData(plaintext);
                string sourcePath = Path.Combine(directory, "source.bin");
                string encryptedPath = Path.Combine(directory, "encrypted.bin");
                string decryptedPath = Path.Combine(directory, "decrypted.bin");
                File.WriteAllBytes(sourcePath, plaintext);

                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    var progress = new CollectingProgress<FileProcessProgress>();
                    byte[] hash = await aes.EncryptFileAsync(sourcePath, encryptedPath, bufferLength: 64,
                            progress: progress, hashAlgorithmType: HashAlgorithmType.SHA256)
                        .WaitAsync(TestTimeout);

                    Assert.Equal(expectedHash, hash);
                    Assert.Equal(aes.GetEncryptedFileSize(plaintext.Length), new FileInfo(encryptedPath).Length);
                    Assert.NotEmpty(progress.Reports);
                    Assert.All(progress.Reports, report =>
                    {
                        Assert.Equal(sourcePath, report.SourceFilePath);
                        Assert.Equal(encryptedPath, report.DestinationFilePath);
                        Assert.Equal(plaintext.Length, report.TotalBytes);
                    });
                    Assert.Equal(plaintext.Length, progress.Reports[^1].ProcessedBytes);
                    long[] processed = progress.Reports.Select(report => report.ProcessedBytes).ToArray();
                    Assert.Equal(processed.OrderBy(value => value), processed);
                }

                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    var progress = new CollectingProgress<FileProcessProgress>();
                    byte[] hash = await aes.DecryptFileAsync(encryptedPath, decryptedPath, bufferLength: 64,
                            progress: progress, hashAlgorithmType: HashAlgorithmType.SHA256)
                        .WaitAsync(TestTimeout);

                    Assert.Equal(expectedHash, hash);
                    Assert.Equal(plaintext, File.ReadAllBytes(decryptedPath));
                    Assert.NotEmpty(progress.Reports);
                    Assert.All(progress.Reports, report =>
                    {
                        Assert.Equal(encryptedPath, report.SourceFilePath);
                        Assert.Equal(decryptedPath, report.DestinationFilePath);
                    });
                    Assert.Equal(plaintext.Length, progress.Reports[^1].ProcessedBytes);
                    long[] processed = progress.Reports.Select(report => report.ProcessedBytes).ToArray();
                    Assert.Equal(processed.OrderBy(value => value), processed);

                    var hashProgress = new CollectingProgress<FileProcessProgress>();
                    byte[] hashOnly = await aes.GetDecryptedFileHashAsync(encryptedPath, HashAlgorithmType.SHA256,
                            bufferLength: 128, progress: hashProgress)
                        .WaitAsync(TestTimeout);

                    Assert.Equal(expectedHash, hashOnly);
                    Assert.NotEmpty(hashProgress.Reports);
                    Assert.All(hashProgress.Reports, report => Assert.Null(report.DestinationFilePath));
                    Assert.Equal(plaintext.Length, hashProgress.Reports[^1].ProcessedBytes);
                    Assert.Equal(plaintext.Length, hashProgress.Reports[^1].TotalBytes);
                }
            }
            finally
            {
                DeleteDirectory(directory);
            }
        }

        [Fact]
        public async Task EncryptAndDecryptFiles_EmptyFile_RoundTrips()
        {
            string directory = NewTempDirectory();
            try
            {
                byte[] key = CreateData(32);
                string sourcePath = Path.Combine(directory, "empty.bin");
                string encryptedPath = Path.Combine(directory, "encrypted.bin");
                string decryptedPath = Path.Combine(directory, "decrypted.bin");
                File.WriteAllBytes(sourcePath, Array.Empty<byte>());

                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    byte[] hash = await aes.EncryptFileAsync(sourcePath, encryptedPath).WaitAsync(TestTimeout);
                    Assert.Null(hash);
                }

                Assert.Equal(32, new FileInfo(encryptedPath).Length);

                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    byte[] hash = await aes.DecryptFileAsync(encryptedPath, decryptedPath).WaitAsync(TestTimeout);
                    Assert.Null(hash);
                }

                Assert.Equal(Array.Empty<byte>(), File.ReadAllBytes(decryptedPath));

                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    byte[] hash = await aes.GetDecryptedFileHashAsync(encryptedPath, HashAlgorithmType.SHA256)
                        .WaitAsync(TestTimeout);
                    Assert.Equal(SHA256.HashData(Array.Empty<byte>()), hash);
                }
            }
            finally
            {
                DeleteDirectory(directory);
            }
        }

        [Theory]
        [InlineData(HashAlgorithmType.MD5)]
        [InlineData(HashAlgorithmType.SHA1)]
        [InlineData(HashAlgorithmType.SHA256)]
        [InlineData(HashAlgorithmType.SHA384)]
        [InlineData(HashAlgorithmType.SHA512)]
        public async Task EncryptAndDecryptFiles_HashAlgorithmType_ReturnsHashOfPlaintext(HashAlgorithmType hashAlgorithmType)
        {
            string directory = NewTempDirectory();
            try
            {
                byte[] key = CreateData(32);
                byte[] plaintext = CreateData(257);
                byte[] expectedHash = ComputeHash(hashAlgorithmType, plaintext);
                string sourcePath = Path.Combine(directory, "source.bin");
                string encryptedPath = Path.Combine(directory, "encrypted.bin");
                string decryptedPath = Path.Combine(directory, "decrypted.bin");
                File.WriteAllBytes(sourcePath, plaintext);

                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    byte[] hash = await aes.EncryptFileAsync(sourcePath, encryptedPath,
                            hashAlgorithmType: hashAlgorithmType)
                        .WaitAsync(TestTimeout);
                    Assert.Equal(expectedHash, hash);
                }

                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    byte[] hash = await aes.DecryptFileAsync(encryptedPath, decryptedPath,
                            hashAlgorithmType: hashAlgorithmType)
                        .WaitAsync(TestTimeout);
                    Assert.Equal(expectedHash, hash);
                }
            }
            finally
            {
                DeleteDirectory(directory);
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(4096)]
        public async Task EncryptAndDecryptFiles_VariousBufferLengths_RoundTrip(int bufferLength)
        {
            string directory = NewTempDirectory();
            try
            {
                byte[] key = CreateData(32);
                byte[] plaintext = CreateData(100);
                string sourcePath = Path.Combine(directory, "source.bin");
                string encryptedPath = Path.Combine(directory, "encrypted.bin");
                string decryptedPath = Path.Combine(directory, "decrypted.bin");
                File.WriteAllBytes(sourcePath, plaintext);

                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    byte[] hash = await aes.EncryptFileAsync(sourcePath, encryptedPath, bufferLength: bufferLength,
                            hashAlgorithmType: HashAlgorithmType.SHA256)
                        .WaitAsync(TestTimeout);
                    Assert.Equal(SHA256.HashData(plaintext), hash);
                }

                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    byte[] hash = await aes.DecryptFileAsync(encryptedPath, decryptedPath, bufferLength: bufferLength,
                            hashAlgorithmType: HashAlgorithmType.SHA256)
                        .WaitAsync(TestTimeout);
                    Assert.Equal(SHA256.HashData(plaintext), hash);
                }

                Assert.Equal(plaintext, File.ReadAllBytes(decryptedPath));
            }
            finally
            {
                DeleteDirectory(directory);
            }
        }

        [Fact]
        public async Task EncryptAndDecryptFiles_ExistingTarget_ThrowIOExceptionWithoutOverwriting()
        {
            string directory = NewTempDirectory();
            try
            {
                byte[] key = CreateData(32);
                string sourcePath = Path.Combine(directory, "source.bin");
                string encryptedPath = Path.Combine(directory, "encrypted.bin");
                string existingPath = Path.Combine(directory, "existing.bin");
                File.WriteAllBytes(sourcePath, CreateData(32));
                byte[] existingContent = { 9, 8, 7 };
                File.WriteAllBytes(existingPath, existingContent);

                using var aes = Aes.Create();
                aes.Key = key;

                IOException encryptException = await Assert.ThrowsAsync<IOException>(
                    () => aes.EncryptFileAsync(sourcePath, existingPath).WaitAsync(TestTimeout));
                Assert.Contains("已存在", encryptException.Message);
                Assert.Equal(existingContent, File.ReadAllBytes(existingPath));

                await aes.EncryptFileAsync(sourcePath, encryptedPath).WaitAsync(TestTimeout);
                IOException decryptException = await Assert.ThrowsAsync<IOException>(
                    () => aes.DecryptFileAsync(encryptedPath, existingPath).WaitAsync(TestTimeout));
                Assert.Contains("已存在", decryptException.Message);
                Assert.Equal(existingContent, File.ReadAllBytes(existingPath));
            }
            finally
            {
                DeleteDirectory(directory);
            }
        }

        [Fact]
        public async Task EncryptAndDecryptFiles_MissingSource_ThrowFileNotFoundException()
        {
            string directory = NewTempDirectory();
            try
            {
                string missingPath = Path.Combine(directory, "missing.bin");
                string targetPath = Path.Combine(directory, "target.bin");
                using var aes = Aes.Create();
                aes.Key = CreateData(32);

                await Assert.ThrowsAsync<FileNotFoundException>(
                    () => aes.EncryptFileAsync(missingPath, targetPath).WaitAsync(TestTimeout));
                Assert.False(File.Exists(targetPath));

                await Assert.ThrowsAsync<FileNotFoundException>(
                    () => aes.DecryptFileAsync(missingPath, targetPath).WaitAsync(TestTimeout));
                Assert.False(File.Exists(targetPath));
            }
            finally
            {
                DeleteDirectory(directory);
            }
        }

        [Fact]
        public async Task EncryptFileAsync_Canceled_ThrowsAndDeletesTarget()
        {
            string directory = NewTempDirectory();
            try
            {
                string sourcePath = Path.Combine(directory, "source.bin");
                string encryptedPath = Path.Combine(directory, "encrypted.bin");
                File.WriteAllBytes(sourcePath, CreateData(64));
                using var aes = Aes.Create();
                aes.Key = CreateData(32);
                using var cts = new CancellationTokenSource();
                cts.Cancel();

                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    () => aes.EncryptFileAsync(sourcePath, encryptedPath, cancellationToken: cts.Token)
                        .WaitAsync(TestTimeout));

                Assert.False(File.Exists(encryptedPath));
            }
            finally
            {
                DeleteDirectory(directory);
            }
        }

        [Fact]
        public async Task DecryptFileAsync_Canceled_ThrowsAndDeletesTarget()
        {
            string directory = NewTempDirectory();
            try
            {
                byte[] key = CreateData(32);
                byte[] plaintext = CreateData(64);
                var encryptedFile = await CreateEncryptedFileAsync(directory, plaintext, key);
                string encryptedPath = encryptedFile.EncryptedPath;
                string decryptedPath = Path.Combine(directory, "decrypted.bin");
                using var aes = Aes.Create();
                aes.Key = key;
                using var cts = new CancellationTokenSource();
                cts.Cancel();

                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    () => aes.DecryptFileAsync(encryptedPath, decryptedPath, cancellationToken: cts.Token)
                        .WaitAsync(TestTimeout));

                Assert.False(File.Exists(decryptedPath));
            }
            finally
            {
                DeleteDirectory(directory);
            }
        }

        [Fact]
        public async Task DecryptFileAsync_InvalidEncryptedData_ThrowsAndDeletesTarget()
        {
            string directory = NewTempDirectory();
            try
            {
                byte[] key = CreateData(32);
                string truncatedPath = Path.Combine(directory, "truncated.bin");
                string badBlockPath = Path.Combine(directory, "badblock.bin");
                string truncatedTarget = Path.Combine(directory, "truncated-target.bin");
                string badBlockTarget = Path.Combine(directory, "badblock-target.bin");
                File.WriteAllBytes(truncatedPath, new byte[] { 1, 2, 3 });
                File.WriteAllBytes(badBlockPath, new byte[16 + 5]);

                using var aes = Aes.Create();
                aes.Key = key;

                await Assert.ThrowsAsync<EndOfStreamException>(
                    () => aes.DecryptFileAsync(truncatedPath, truncatedTarget).WaitAsync(TestTimeout));
                Assert.False(File.Exists(truncatedTarget));

                await Assert.ThrowsAsync<CryptographicException>(
                    () => aes.DecryptFileAsync(badBlockPath, badBlockTarget).WaitAsync(TestTimeout));
                Assert.False(File.Exists(badBlockTarget));

                await Assert.ThrowsAsync<CryptographicException>(
                    () => aes.GetDecryptedFileHashAsync(badBlockPath, HashAlgorithmType.SHA256)
                        .WaitAsync(TestTimeout));
            }
            finally
            {
                DeleteDirectory(directory);
            }
        }

        [Fact]
        public async Task EncryptAndDecryptFiles_CopySourceAttributes()
        {
            string directory = NewTempDirectory();
            try
            {
                byte[] key = CreateData(32);
                string sourcePath = Path.Combine(directory, "source.bin");
                string encryptedPath = Path.Combine(directory, "encrypted.bin");
                string decryptedPath = Path.Combine(directory, "decrypted.bin");
                File.WriteAllBytes(sourcePath, CreateData(128));
                File.SetAttributes(sourcePath, FileAttributes.ReadOnly);

                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    await aes.EncryptFileAsync(sourcePath, encryptedPath).WaitAsync(TestTimeout);
                }

                Assert.True(File.GetAttributes(encryptedPath).HasFlag(FileAttributes.ReadOnly));

                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    await aes.DecryptFileAsync(encryptedPath, decryptedPath).WaitAsync(TestTimeout);
                }

                Assert.True(File.GetAttributes(decryptedPath).HasFlag(FileAttributes.ReadOnly));
            }
            finally
            {
                DeleteDirectory(directory);
            }
        }

        [Fact]
        public async Task DecryptFileAsync_ProgressTotal_ShouldMatchProcessedBytes()
        {
            string directory = NewTempDirectory();
            try
            {
                byte[] key = CreateData(32);
                byte[] plaintext = CreateData(64);
                string encryptedPath = (await CreateEncryptedFileAsync(directory, plaintext, key)).EncryptedPath;
                string decryptedPath = Path.Combine(directory, "decrypted.bin");
                using var aes = Aes.Create();
                aes.Key = key;
                var progress = new CollectingProgress<FileProcessProgress>();

                await aes.DecryptFileAsync(encryptedPath, decryptedPath, progress: progress).WaitAsync(TestTimeout);

                Assert.NotEmpty(progress.Reports);
                FileProcessProgress last = progress.Reports[^1];
                Assert.Equal(plaintext.Length, last.ProcessedBytes);
                Assert.Equal(last.ProcessedBytes, last.TotalBytes);
            }
            finally
            {
                DeleteDirectory(directory);
            }
        }

        [Fact]
        public async Task EncryptAndDecryptFiles_ShouldCopyAttributesExactly()
        {
            string directory = NewTempDirectory();
            try
            {
                byte[] key = CreateData(32);
                string sourcePath = Path.Combine(directory, "source.bin");
                string encryptedPath = Path.Combine(directory, "encrypted.bin");
                File.WriteAllBytes(sourcePath, CreateData(128));
                File.SetAttributes(sourcePath, FileAttributes.ReadOnly);

                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    await aes.EncryptFileAsync(sourcePath, encryptedPath).WaitAsync(TestTimeout);
                }

                Assert.Equal(File.GetAttributes(sourcePath), File.GetAttributes(encryptedPath));
            }
            finally
            {
                DeleteDirectory(directory);
            }
        }
    }
}
