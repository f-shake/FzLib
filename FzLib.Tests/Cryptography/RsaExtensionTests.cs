using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using FzLib.Cryptography;
using Xunit;

namespace FzLib.Tests.Cryptography
{
    public class RsaExtensionTests
    {
        private static byte[] CreateData(int length, int seed = 20261219)
        {
            var data = new byte[length];
            new Random(seed).NextBytes(data);
            return data;
        }

        private static string ToXml(RSAParameters parameters, bool includePrivate)
        {
            var builder = new StringBuilder();
            builder.Append("<RSAKeyValue>");
            builder.Append("<Modulus>").Append(Convert.ToBase64String(parameters.Modulus)).Append("</Modulus>");
            builder.Append("<Exponent>").Append(Convert.ToBase64String(parameters.Exponent)).Append("</Exponent>");
            if (includePrivate)
            {
                builder.Append("<P>").Append(Convert.ToBase64String(parameters.P)).Append("</P>");
                builder.Append("<Q>").Append(Convert.ToBase64String(parameters.Q)).Append("</Q>");
                builder.Append("<DP>").Append(Convert.ToBase64String(parameters.DP)).Append("</DP>");
                builder.Append("<DQ>").Append(Convert.ToBase64String(parameters.DQ)).Append("</DQ>");
                builder.Append("<InverseQ>").Append(Convert.ToBase64String(parameters.InverseQ)).Append("</InverseQ>");
                builder.Append("<D>").Append(Convert.ToBase64String(parameters.D)).Append("</D>");
            }
            builder.Append("</RSAKeyValue>");
            return builder.ToString();
        }

        private static string ToSubjectPublicKeyPem(byte[] der)
        {
            return "-----BEGIN PUBLIC KEY-----\n" + Convert.ToBase64String(der) + "\n-----END PUBLIC KEY-----";
        }

        private static string ToPkcs1PrivateKeyPem(byte[] der)
        {
            return "-----BEGIN RSA PRIVATE KEY-----\n" + Convert.ToBase64String(der) +
                   "\n-----END RSA PRIVATE KEY-----";
        }

        [Fact]
        public void Create_DefaultAndExplicitKeySize_ReturnsProviderWithKeySize()
        {
            using var defaultProvider = RsaExtension.Create();
            using var explicitProvider = RsaExtension.Create(2048);

            Assert.Equal(1024, defaultProvider.KeySize);
            Assert.Equal(2048, explicitProvider.KeySize);
        }

        [Theory]
        [InlineData(1024, false, 117, 128)]
        [InlineData(1024, true, 62, 128)]
        [InlineData(2048, false, 245, 256)]
        [InlineData(2048, true, 126, 256)]
        public void GetEncryptAndDecryptBufferLength_ReturnsExpected(
            int keySize, bool useOaep, int expectedEncryptBufferLength, int expectedDecryptBufferLength)
        {
            using var rsa = RsaExtension.Create(keySize);

            Assert.Equal(expectedEncryptBufferLength, rsa.GetEncryptBufferLength(useOaep));
            Assert.Equal(expectedDecryptBufferLength, rsa.GetDecryptBufferLength());
        }

        [Fact]
        public void GetPrivateAndPublicParameters_ReturnExpectedComponents()
        {
            using var rsa = RsaExtension.Create(1024);

            RSAParameters privateParameters = rsa.GetPrivateParameters();
            Assert.NotNull(privateParameters.Modulus);
            Assert.NotNull(privateParameters.Exponent);
            Assert.NotNull(privateParameters.D);
            Assert.NotNull(privateParameters.P);
            Assert.NotNull(privateParameters.Q);
            Assert.NotNull(privateParameters.DP);
            Assert.NotNull(privateParameters.DQ);
            Assert.NotNull(privateParameters.InverseQ);
            Assert.Equal(128, privateParameters.Modulus.Length);
            Assert.Equal(new byte[] { 1, 0, 1 }, privateParameters.Exponent);

            RSAParameters publicParameters = rsa.GetPublicParameters();
            Assert.NotNull(publicParameters.Modulus);
            Assert.NotNull(publicParameters.Exponent);
            Assert.Null(publicParameters.D);
            Assert.Null(publicParameters.P);
            Assert.Null(publicParameters.Q);
            Assert.Null(publicParameters.DP);
            Assert.Null(publicParameters.DQ);
            Assert.Null(publicParameters.InverseQ);
            Assert.Equal(privateParameters.Modulus, publicParameters.Modulus);
            Assert.Equal(privateParameters.Exponent, publicParameters.Exponent);
        }

        [Fact]
        public void CreateProvider_PrivateParameters_ImportsFullKey()
        {
            using var original = RsaExtension.Create(1024);
            RSAParameters parameters = original.GetPrivateParameters();

            using var imported = RsaExtension.CreateProvider(parameters, 1024);

            Assert.Equal(1024, imported.KeySize);
            Assert.Equal(parameters.Modulus, imported.GetPrivateParameters().Modulus);
            Assert.Equal(parameters.D, imported.GetPrivateParameters().D);
            byte[] data = CreateData(40);
            byte[] ciphertext = original.Encrypt(data, false);
            Assert.Equal(data, imported.Decrypt(ciphertext, false));
        }

        [Fact]
        public void CreateProvider_DefaultKeySize_ImportsPublicParameters()
        {
            using var original = RsaExtension.Create(1024);

            using var imported = RsaExtension.CreateProvider(original.GetPublicParameters());

            Assert.Equal(1024, imported.KeySize);
            Assert.Equal(original.GetPublicParameters().Modulus, imported.GetPublicParameters().Modulus);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void EncryptLong_And_DecryptLong_RoundTripForVariousLengths(bool useOaep)
        {
            using var rsa = RsaExtension.Create(1024);
            int bufferSize = rsa.GetEncryptBufferLength(useOaep);
            int[] lengths = { 0, 1, bufferSize - 1, bufferSize, bufferSize + 1, bufferSize * 2 + 7 };

            foreach (int length in lengths)
            {
                byte[] data = CreateData(length);
                byte[] encrypted = rsa.EncryptLong(data, useOaep);
                int expectedBlocks = length == 0 ? 0 : (length + bufferSize - 1) / bufferSize;

                Assert.Equal(rsa.KeySize / 8 * expectedBlocks, encrypted.Length);
                Assert.Equal(data, rsa.DecryptLong(encrypted, useOaep));
            }
        }

        [Theory]
        [InlineData(1024, false)]
        [InlineData(1024, true)]
        [InlineData(2048, false)]
        [InlineData(2048, true)]
        public void EncryptLong_And_DecryptLong_RoundTripForKeySizes(int keySize, bool useOaep)
        {
            using var rsa = RsaExtension.Create(keySize);
            int bufferSize = rsa.GetEncryptBufferLength(useOaep);
            byte[] data = CreateData(bufferSize + 3);

            byte[] encrypted = rsa.EncryptLong(data, useOaep);

            Assert.Equal(rsa.KeySize / 8 * 2, encrypted.Length);
            Assert.Equal(data, rsa.DecryptLong(encrypted, useOaep));
        }

        [Fact]
        public void DecryptLong_PublicOnlyProvider_ThrowsExceptionWithInnerCryptographicException()
        {
            using var original = RsaExtension.Create(1024);
            using var publicOnly = RsaExtension.CreateProvider(original.GetPublicParameters());
            byte[] data = CreateData(20);
            byte[] encrypted = publicOnly.EncryptLong(data, false);

            Assert.Equal(data, original.DecryptLong(encrypted, false));

            var ex = Assert.Throws<Exception>(() => publicOnly.DecryptLong(encrypted, false));
            Assert.Equal("私钥不存在", ex.Message);
            Assert.IsAssignableFrom<CryptographicException>(ex.InnerException);
        }

        [Theory]
        [InlineData(5)]
        [InlineData(127)]
        [InlineData(128)]
        [InlineData(129)]
        public void DecryptLong_InvalidCiphertextLength_ThrowsCryptographicException(int length)
        {
            using var rsa = RsaExtension.Create(1024);

            Assert.ThrowsAny<CryptographicException>(() => rsa.DecryptLong(new byte[length], false));
        }

        [Fact]
        public void DecryptLong_ValidBlockFollowedByPartialBlock_ThrowsCryptographicException()
        {
            using var rsa = RsaExtension.Create(1024);
            byte[] encrypted = rsa.EncryptLong(CreateData(16), false);
            byte[] corrupted = new byte[encrypted.Length + 5];
            Array.Copy(encrypted, corrupted, encrypted.Length);

            Assert.ThrowsAny<CryptographicException>(() => rsa.DecryptLong(corrupted, false));
        }

        [Fact]
        public void ToPemPublicKey_ProducesPemThatImportsAsPublicKey()
        {
            using var original = RsaExtension.Create(1024);

            string pem = original.ToPemPublicKey();

            Assert.StartsWith("-----BEGIN PUBLIC KEY-----", pem);
            Assert.EndsWith("-----END PUBLIC KEY-----", pem);
            Assert.DoesNotContain("\r", pem);

            using var imported = RsaExtension.Create(1024);
            RSACryptoServiceProvider returned = imported.ImportPemKey(pem);
            Assert.Same(imported, returned);
            Assert.Equal(original.GetPublicParameters().Modulus, imported.GetPublicParameters().Modulus);
            Assert.Equal(original.GetPublicParameters().Exponent, imported.GetPublicParameters().Exponent);

            byte[] data = Encoding.UTF8.GetBytes("FzLib RSA 测试");
            byte[] ciphertext = imported.Encrypt(data, false);
            Assert.Equal(data, original.Decrypt(ciphertext, false));
        }

        [Fact]
        public void ImportPemKey_SubjectPublicKeyInfoPem_ImportsPublicKey()
        {
            using var source = RSA.Create(1024);
            string pem = source.ExportSubjectPublicKeyInfoPem();
            using var provider = RsaExtension.Create(1024);

            RSACryptoServiceProvider returned = provider.ImportPemKey(pem);

            Assert.Same(provider, returned);
            Assert.Equal(source.ExportParameters(false).Modulus, provider.GetPublicParameters().Modulus);
            Assert.Equal(source.ExportParameters(false).Exponent, provider.GetPublicParameters().Exponent);
            byte[] data = CreateData(32);
            byte[] ciphertext = provider.Encrypt(data, false);
            Assert.Equal(data, source.Decrypt(ciphertext, RSAEncryptionPadding.Pkcs1));
        }

        [Fact]
        public void ImportPemKey_Pkcs1PrivateKey_ImportsFullKey()
        {
            using var source = RSA.Create(1024);
            string pem = source.ExportRSAPrivateKeyPem();
            using var provider = RsaExtension.Create(1024);

            RSACryptoServiceProvider returned = provider.ImportPemKey(pem);

            Assert.Same(provider, returned);
            byte[] data = CreateData(64);
            byte[] signature = provider.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            Assert.True(source.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
            byte[] ciphertext = source.Encrypt(data, RSAEncryptionPadding.Pkcs1);
            Assert.Equal(data, provider.Decrypt(ciphertext, false));
        }

        [Theory]
        [InlineData("")]
        [InlineData("not a pem")]
        [InlineData("-----BEGIN PUBLIC KEY-----")]
        [InlineData("-----BEGIN PUBLIC KEY-----\nAAAA\n-----END PUBLIC KEY-----")]
        [InlineData("-----BEGIN PUBLIC KEY-----\n!!!!\n-----END PUBLIC KEY-----")]
        [InlineData("-----BEGIN RSA PRIVATE KEY-----\nAAAA\n-----END RSA PRIVATE KEY-----")]
        [InlineData("-----BEGIN RSA PRIVATE KEY-----\n-----END RSA PRIVATE KEY-----")]
        public void ImportPemKey_InvalidPem_ThrowsFormatException(string pem)
        {
            using var provider = RsaExtension.Create(1024);

            var ex = Assert.Throws<FormatException>(() => provider.ImportPemKey(pem));

            Assert.Equal("PEM格式不正确", ex.Message);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ImportPemKey_PublicKeyWithSurroundingWhitespace_ShouldImport(bool trailingWhitespace)
        {
            using var source = RSA.Create(1024);
            string pem = source.ExportSubjectPublicKeyInfoPem();
            pem = trailingWhitespace ? pem + "\n" : "\n" + pem;
            using var provider = RsaExtension.Create(1024);

            provider.ImportPemKey(pem);

            Assert.Equal(source.ExportParameters(false).Modulus, provider.GetPublicParameters().Modulus);
        }

        [Fact]
        public void ImportPemKey_Pkcs8PrivateKey_ShouldImportFullKey()
        {
            using var source = RSA.Create(1024);
            string pem = source.ExportPkcs8PrivateKeyPem();
            using var provider = RsaExtension.Create(1024);

            provider.ImportPemKey(pem);

            byte[] data = CreateData(32);
            byte[] signature = provider.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            Assert.True(source.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
        }

        [Fact]
        public void ImportPemKey_SubjectPublicKeyInfoPem2048_ImportsPublicKey()
        {
            using var source = RSA.Create(2048);
            string pem = source.ExportSubjectPublicKeyInfoPem();
            using var provider = RsaExtension.Create(2048);

            provider.ImportPemKey(pem);

            Assert.Equal(256, provider.GetPublicParameters().Modulus.Length);
            byte[] data = CreateData(32);
            byte[] ciphertext = provider.Encrypt(data, false);
            Assert.Equal(data, source.Decrypt(ciphertext, RSAEncryptionPadding.Pkcs1));
        }

        [Fact]
        public void ImportPemKey_Pkcs1PrivateKey2048_ImportsFullKey()
        {
            using var source = RSA.Create(2048);
            string pem = source.ExportRSAPrivateKeyPem();
            using var provider = RsaExtension.Create(2048);

            provider.ImportPemKey(pem);

            byte[] data = CreateData(32);
            byte[] signature = provider.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            Assert.True(source.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
        }

        [Fact]
        public void ImportPemKey_PublicKeyWithMalformedDer_ThrowsFormatException()
        {
            byte[] validDer;
            using (var key = RSA.Create(1024))
            {
                validDer = key.ExportSubjectPublicKeyInfo();
            }

            var malformedDers = new List<byte[]>();
            for (int i = 0; i < 8; i++)
            {
                malformedDers.Add((byte[])validDer.Clone());
            }
            malformedDers[0][0] = 0x31; // 外层 SEQUENCE 标签错误
            malformedDers[1][3] = 0x31; // AlgorithmIdentifier SEQUENCE 标签错误
            malformedDers[2][18] = 0x02; // BIT STRING 标签错误
            malformedDers[3][21] = 0x01; // unused bits 不为 0
            malformedDers[4][22] = 0x31; // RSAPublicKey SEQUENCE 标签错误
            malformedDers[5][25] = 0x03; // Modulus INTEGER 标签错误
            malformedDers[6][validDer.Length - 5] = 0x03; // Exponent INTEGER 标签错误
            malformedDers[7] = validDer[..^4]; // 截断，解析时抛出 EndOfStreamException

            foreach (byte[] der in malformedDers)
            {
                using var provider = RsaExtension.Create(1024);
                Assert.Throws<FormatException>(() => provider.ImportPemKey(ToSubjectPublicKeyPem(der)));
            }
        }

        [Fact]
        public void ImportPemKey_PrivateKeyWithMalformedDer_ThrowsFormatException()
        {
            byte[] validDer;
            using (var key = RSA.Create(1024))
            {
                validDer = key.ExportRSAPrivateKey();
            }

            var malformedDers = new List<byte[]>();
            for (int i = 0; i < 4; i++)
            {
                malformedDers.Add((byte[])validDer.Clone());
            }
            malformedDers[0][0] = 0x31; // 外层 SEQUENCE 标签错误
            malformedDers[1][4] = 0x03; // Version 的 INTEGER 标签错误
            malformedDers[2][6] = 0x01; // Version 值不为 0
            malformedDers[3] = validDer[..5]; // 截断，解析时抛出 EndOfStreamException

            foreach (byte[] der in malformedDers)
            {
                using var provider = RsaExtension.Create(1024);
                Assert.Throws<FormatException>(() => provider.ImportPemKey(ToPkcs1PrivateKeyPem(der)));
            }
        }

        [Theory]
        [InlineData("-----BEGIN RSA PRIVATE KEY-----\n!!!!\n-----END RSA PRIVATE KEY-----")]
        [InlineData("-----BEGIN RSA PRIVATE KEY-----\nProc-Type: 4,ENCRYPTED\nDEK-Info: AES-256-CBC,00112233445566778899AABBCCDDEEFF\n\nAAAA\n-----END RSA PRIVATE KEY-----")]
        [InlineData("-----BEGIN RSA PRIVATE KEY-----\nProc-Type: 4,ENCRYPTED\nDEK-Info: DES-EDE3-CBC,00112233445566778899AABBCCDDEEFF\ngarbage\n-----END RSA PRIVATE KEY-----")]
        public void ImportPemKey_LegacyEncryptedFormatWithInvalidContent_ThrowsFormatException(string pem)
        {
            using var provider = RsaExtension.Create(1024);

            Assert.Throws<FormatException>(() => provider.ImportPemKey(pem));
        }

        [Fact]
        public void ImportXmlKey_PrivateKeyXml_ImportsFullKey()
        {
            using var original = RsaExtension.Create(1024);
            string xml = ToXml(original.GetPrivateParameters(), includePrivate: true);
            using var imported = RsaExtension.Create(1024);

            RSACryptoServiceProvider returned = imported.ImportXmlKey(xml);

            Assert.Same(imported, returned);
            byte[] data = CreateData(64);
            byte[] signature = imported.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            Assert.True(original.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
            byte[] ciphertext = original.Encrypt(data, false);
            Assert.Equal(data, imported.Decrypt(ciphertext, false));
        }

        [Fact]
        public void ImportXmlKey_PublicKeyXml_ImportsPublicOnlyKey()
        {
            using var original = RsaExtension.Create(1024);
            string xml = ToXml(original.GetPublicParameters(), includePrivate: false);
            using var imported = RsaExtension.Create(1024);

            imported.ImportXmlKey(xml);

            Assert.Equal(original.GetPublicParameters().Modulus, imported.GetPublicParameters().Modulus);
            Assert.Equal(original.GetPublicParameters().Exponent, imported.GetPublicParameters().Exponent);
            byte[] data = CreateData(33);
            byte[] ciphertext = imported.Encrypt(data, false);
            Assert.Equal(data, original.Decrypt(ciphertext, false));
            Assert.ThrowsAny<CryptographicException>(() => imported.GetPrivateParameters());
        }

        [Fact]
        public void ImportXmlKey_MalformedXml_ThrowsXmlException()
        {
            using var provider = RsaExtension.Create(1024);

            Assert.Throws<XmlException>(() => provider.ImportXmlKey("<RSAKeyValue>"));
        }

        [Fact]
        public void ImportXmlKey_InvalidBase64_ThrowsFormatException()
        {
            using var provider = RsaExtension.Create(1024);
            const string xml = "<RSAKeyValue><Modulus>!!!</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";

            Assert.Throws<FormatException>(() => provider.ImportXmlKey(xml));
        }
    }
}
