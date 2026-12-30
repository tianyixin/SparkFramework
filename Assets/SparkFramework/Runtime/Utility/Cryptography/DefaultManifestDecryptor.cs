using UnityEngine.Scripting;
using YooAsset;

namespace Spark.Runtime.Cryptography
{
    /// <summary>
    /// 默认的资源清单解密器
    /// </summary>
    [Preserve]
    public sealed class DefaultManifestDecryptor : IManifestDecryptor
    {
        public byte[] Decrypt(byte[] fileData)
        {
            return DefaultResourceCipher.Decrypt(fileData);
        }
    }
}
