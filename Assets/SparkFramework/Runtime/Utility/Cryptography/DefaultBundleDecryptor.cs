using System.IO;
using UnityEngine.Scripting;
using YooAsset;

namespace Spark.Runtime.Cryptography
{
    /// <summary>
    /// 默认的 AssetBundle 解密器
    /// </summary>
    [Preserve]
    public sealed class DefaultBundleDecryptor : IBundleMemoryDecryptor
    {
        public byte[] GetDecryptedData(BundleDecryptArgs args)
        {
            var data = args.FileData ?? File.ReadAllBytes(args.FilePath);
            return DefaultResourceCipher.Decrypt(data);
        }
    }
}
