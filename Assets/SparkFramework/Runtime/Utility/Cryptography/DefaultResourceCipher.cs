using System;
using System.Security.Cryptography;

namespace Spark.Runtime.Cryptography
{
    /// <summary>
    /// 默认资源加解密算法，密文为 16 字节 IV 加 AES-CBC 数据
    /// </summary>
    public static class DefaultResourceCipher
    {
        private static readonly byte[] Key =
        {
            0x51, 0x96, 0xCF, 0x12, 0x6A, 0x1F, 0xD7, 0x72,
            0x73, 0x31, 0x13, 0x22, 0x89, 0xF4, 0x95, 0x38,
            0x7C, 0x2B, 0x49, 0x66, 0x7D, 0x05, 0x26, 0xF2,
            0x85, 0xD1, 0x6C, 0xAC, 0x23, 0x03, 0x45, 0xDF
        };

        public static byte[] Encrypt(byte[] data)
        {
            using var hmac = new HMACSHA256(Key);
            var iv = new byte[16];
            Buffer.BlockCopy(hmac.ComputeHash(data), 0, iv, 0, iv.Length);
            using var aes = new AesManaged { Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7 };
            using var encryptor = aes.CreateEncryptor(Key, iv);
            var encrypted = encryptor.TransformFinalBlock(data, 0, data.Length);
            var result = new byte[iv.Length + encrypted.Length];
            Buffer.BlockCopy(iv, 0, result, 0, iv.Length);
            Buffer.BlockCopy(encrypted, 0, result, iv.Length, encrypted.Length);
            return result;
        }

        public static byte[] Decrypt(byte[] data)
        {
            var iv = new byte[16];
            Buffer.BlockCopy(data, 0, iv, 0, iv.Length);
            using var aes = new AesManaged { Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7 };
            using var decryptor = aes.CreateDecryptor(Key, iv);
            return decryptor.TransformFinalBlock(data, iv.Length, data.Length - iv.Length);
        }
    }
}
