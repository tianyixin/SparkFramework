using Spark.Runtime.Cryptography;
using YooAsset;

namespace Spark.Editor.Cryptography
{
    /// <summary>
    /// 供 YooAsset 构建管线使用的默认清单加密器。
    /// </summary>
    public sealed class DefaultManifestEncryptor : IManifestEncryptor
    {
        public byte[] Encrypt(byte[] fileData)
        {
            return DefaultResourceCipher.Encrypt(fileData);
        }
    }
}
