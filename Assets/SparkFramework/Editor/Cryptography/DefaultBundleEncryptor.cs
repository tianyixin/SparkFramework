using System.IO;
using Spark.Runtime.Cryptography;
using YooAsset;

namespace Spark.Editor.Cryptography
{
    /// <summary>
    /// 供 YooAsset 构建管线使用的默认 AssetBundle 加密器。
    /// </summary>
    public sealed class DefaultBundleEncryptor : IBundleEncryptor
    {
        public BundleEncryptResult Encrypt(BundleEncryptArgs args)
        {
            var data = File.ReadAllBytes(args.FilePath);
            return new BundleEncryptResult(true, DefaultResourceCipher.Encrypt(data));
        }
    }
}
