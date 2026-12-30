using System;
using Spark.Runtime.Extensions;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 通过序列化标识引用主资源或子资源。
    /// </summary>
    [Serializable]
    public class AssetReference<T> where T : Object
    {
        [SerializeField] private string packageName;
        [SerializeField] private string assetGuid;
        [SerializeField] private long localFileId;
        [SerializeField] private string subAssetName;
        [SerializeField] private string resourcesPath;

        internal string AssetGuid => assetGuid;
        internal long LocalFileId => localFileId;

        public string PackageName => packageName;
        public string SubAssetName => subAssetName;
        public string ResourcesPath => resourcesPath;

        /// <summary>
        /// 是否为资源包中的资源
        /// </summary>
        public bool IsPackageAsset => resourcesPath.IsNullOrEmpty();
    }
}