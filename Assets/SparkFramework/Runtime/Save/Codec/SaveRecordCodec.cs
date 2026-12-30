using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using MemoryPack;
using Spark.Runtime.Core;
using Spark.Runtime.Extensions;

namespace Spark.Runtime.Save
{
    /// <summary>
    /// 存储记录的序列化与加解密
    /// </summary>
    internal static class SaveRecordCodec
    {
        private const byte FormatVersion = 1;
        private const byte Plaintext = 0;
        private const byte Encrypted = 1;
        private const int HeaderLength = 2;
        private const int IvLength = 16;
        private const int KeyTextLength = 32;

        private static byte[] encryptionKey;

        static SaveRecordCodec()
        {
            var key = Framework.Settings.Save.EncryptionKey;
            if (key.IsNullOrEmpty())
                return;

            var normalizedKey = key.Length > KeyTextLength ? key.Substring(0, KeyTextLength) : key.PadRight(KeyTextLength, '0');
            using var sha256 = SHA256.Create();
            encryptionKey = sha256.ComputeHash(Encoding.UTF8.GetBytes(normalizedKey));
        }

        internal static byte[] Encode<TRecord>(TRecord record) where TRecord : class
        {
            var payload = MemoryPackSerializer.Serialize(record);
            if (encryptionKey != null)
                return Encrypt(payload);

            var content = new byte[HeaderLength + payload.Length];
            content[0] = FormatVersion;
            content[1] = Plaintext;
            Buffer.BlockCopy(payload, 0, content, HeaderLength, payload.Length);
            return content;
        }

        internal static TRecord Decode<TRecord>(byte[] content) where TRecord : class
        {
            if (content.Length <= HeaderLength || content[0] != FormatVersion)
                throw new InvalidDataException("[Spark.Save]存档记录的格式版本无效");

            var record = content[1] switch
            {
                Plaintext => MemoryPackSerializer.Deserialize<TRecord>(content.AsSpan(HeaderLength)),
                Encrypted => MemoryPackSerializer.Deserialize<TRecord>(Decrypt(content)),
                _ => throw new InvalidDataException("[Spark.Save]存档记录的加密标志无效"),
            };

            if (record == null)
                throw new InvalidDataException("[Spark.Save]存档记录不能为空");

            if (record is SlotRecord slot)
            {
                if (slot.Info?.CommitId == null || slot.Info.AccountId == null)
                    throw new InvalidDataException("[Spark.Save]槽位缺少摘要信息");

                if ((slot.Data == null) != (slot.Version == 0))
                    throw new InvalidDataException("[Spark.Save]存档进度与版本不匹配");
            }

            return record;
        }

        internal static byte[] EncodeData<T>(T data)
        {
            if (data is null)
                throw new ArgumentNullException(nameof(data), "[Spark.Save]存档进度不能为空");

            return MemoryPackSerializer.Serialize(data);
        }

        internal static T DecodeData<T>(byte[] data)
        {
            return MemoryPackSerializer.Deserialize<T>(data);
        }

        private static byte[] Encrypt(byte[] payload)
        {
            using var aes = new AesManaged { Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7 };
            aes.GenerateIV();
            var iv = aes.IV;
            using var encryptor = aes.CreateEncryptor(encryptionKey, iv);
            var ciphertext = encryptor.TransformFinalBlock(payload, 0, payload.Length);
            var content = new byte[HeaderLength + IvLength + ciphertext.Length];
            content[0] = FormatVersion;
            content[1] = Encrypted;
            Buffer.BlockCopy(iv, 0, content, HeaderLength, IvLength);
            Buffer.BlockCopy(ciphertext, 0, content, HeaderLength + IvLength, ciphertext.Length);
            return content;
        }

        private static byte[] Decrypt(byte[] content)
        {
            if (encryptionKey == null)
                throw new CryptographicException("[Spark.Save]存档密钥不存在");

            var ciphertextOffset = HeaderLength + IvLength;
            var ciphertextLength = content.Length - ciphertextOffset;
            if (ciphertextLength <= 0 || ciphertextLength % IvLength != 0)
                throw new CryptographicException("[Spark.Save]存档密文长度无效");

            var iv = new byte[IvLength];
            Buffer.BlockCopy(content, HeaderLength, iv, 0, IvLength);
            using var aes = new AesManaged { Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7 };
            using var decryptor = aes.CreateDecryptor(encryptionKey, iv);
            return decryptor.TransformFinalBlock(content, ciphertextOffset, ciphertextLength);
        }
    }
}