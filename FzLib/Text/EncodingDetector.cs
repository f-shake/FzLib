using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace FzLib.Text
{
    public static class EncodingDetector
    {
        private const int SampleSize = 4096;

        static EncodingDetector()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        /// <summary>
        /// 通过字节数组检测文本编码
        /// </summary>
        public static Encoding DetectFromBytes(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
            {
                return null;
            }

            using var stream = new MemoryStream(bytes);
            return DetectFromStream(stream);
        }

        /// <summary>
        /// 通过文件路径检测文本编码
        /// </summary>
        public static Encoding DetectFromFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("File not found", filePath);
            }

            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return DetectFromStream(fs);
        }
        /// <summary>
        /// 通过流检测文本编码（核心实现）
        /// </summary>
        public static Encoding DetectFromStream(Stream stream)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }
            if (!stream.CanRead)
            {
                throw new ArgumentException("Stream is not readable", nameof(stream));
            }

            long originalPosition = stream.CanSeek ? stream.Position : -1;
            try
            {
                // 4字节只够判断BOM；无BOM的情况需要更长的样本才能可靠判断UTF-8是否合法。
                byte[] buffer = new byte[SampleSize];
                int bytesRead = 0;
                while (bytesRead < buffer.Length)
                {
                    int read = stream.Read(buffer, bytesRead, buffer.Length - bytesRead);
                    if (read == 0)
                    {
                        break;
                    }
                    bytesRead += read;
                }

                if (bytesRead == 0)
                {
                    return null;
                }

                // UTF-32 LE 的BOM前2字节与UTF-16 LE相同，必须先判断4字节标记。
                if (bytesRead >= 4)
                {
                    if (buffer[0] == 0xFF && buffer[1] == 0xFE && buffer[2] == 0x00 && buffer[3] == 0x00)
                    {
                        return Encoding.UTF32;
                    }
                    if (buffer[0] == 0x00 && buffer[1] == 0x00 && buffer[2] == 0xFE && buffer[3] == 0xFF)
                    {
                        return new UTF32Encoding(bigEndian: true, byteOrderMark: true);
                    }
                }

                if (bytesRead >= 3 && buffer[0] == 0xEF && buffer[1] == 0xBB && buffer[2] == 0xBF)
                {
                    return Encoding.UTF8;
                }
                if (bytesRead >= 2)
                {
                    if (buffer[0] == 0xFF && buffer[1] == 0xFE) return Encoding.Unicode;
                    if (buffer[0] == 0xFE && buffer[1] == 0xFF) return Encoding.BigEndianUnicode;
                }

                if (IsLikelyUtf8(buffer, bytesRead, bytesRead == buffer.Length))
                {
                    return Encoding.UTF8;
                }

                return GetFallbackEncoding();
            }
            finally
            {
                if (originalPosition >= 0)
                {
                    stream.Position = originalPosition;
                }
            }
        }

        private static Encoding GetFallbackEncoding()
        {
            int codePage = CultureInfo.InstalledUICulture.TextInfo.ANSICodePage;
            if (codePage > 0 && codePage != Encoding.UTF8.CodePage)
            {
                try
                {
                    return Encoding.GetEncoding(codePage);
                }
                catch (ArgumentException)
                {
                }
                catch (NotSupportedException)
                {
                }
            }

            // 没有可用系统代码页时，Latin-1能保持单字节内容而不误报为UTF-8。
            return Encoding.Latin1;
        }

        /// <summary>
        /// 快速判断可能是UTF8编码（无BOM）
        /// </summary>
        private static bool IsLikelyUtf8(byte[] buffer, int length, bool mayBeTruncated)
        {
            try
            {
                // 简单检查UTF8多字节序列模式
                for (int i = 0; i < length;)
                {
                    byte b = buffer[i];
                    if (b <= 0x7F) { i++; continue; }

                    int bytesToFollow = 0;
                    if ((b & 0xE0) == 0xC0) bytesToFollow = 1;
                    else if ((b & 0xF0) == 0xE0) bytesToFollow = 2;
                    else if ((b & 0xF8) == 0xF0) bytesToFollow = 3;
                    else return false;

                    while (bytesToFollow-- > 0)
                    {
                        if (++i >= length) return mayBeTruncated;
                        if ((buffer[i] & 0xC0) != 0x80) return false;
                    }
                    i++;
                }
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
