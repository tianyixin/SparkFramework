using System.Collections.Generic;
using YooAsset;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 按资源包名生成远端下载地址
    /// </summary>
    internal sealed class PackageRemoteService : IRemoteService
    {
        private readonly string[] packageRootUrls;

        internal PackageRemoteService(string packageName, string[] rootUrls)
        {
            packageRootUrls = new string[rootUrls.Length];
            for (var i = 0; i < rootUrls.Length; i++)
            {
                packageRootUrls[i] = $"{rootUrls[i].TrimEnd('/')}/{packageName}";
            }
        }

        public IReadOnlyList<string> GetRemoteUrls(string fileName)
        {
            var urls = new string[packageRootUrls.Length];
            for (var i = 0; i < packageRootUrls.Length; i++)
            {
                urls[i] = $"{packageRootUrls[i]}/{fileName}";
            }

            return urls;
        }
    }
}
