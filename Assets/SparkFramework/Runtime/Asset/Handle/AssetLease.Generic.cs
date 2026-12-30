using UnityEngine;
using YooAsset;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 指定类型的资源租约
    /// </summary>
    internal sealed class AssetLease<T> : AssetLease, IAssetLease<T> where T : Object
    {
        public new T Asset => base.Asset as T;

        internal AssetLease(AssetHandle handle) : base(handle)
        {
        }

        internal AssetLease(Object asset, string location) : base(asset, location)
        {
        }
    }
}
