using Spark.Runtime.Core;
using Spark.Runtime.Logger;
using UnityEngine;
using YooAsset;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 资源租约，持有 YooAsset 句柄或 Resources 资源，释放时归还
    /// </summary>
    internal class AssetLease : DisposableObject, IAssetLease
    {
        private readonly AssetHandle handle;
        private Object asset;

        public bool IsValid => IsDisposed == false && (handle?.IsValid ?? asset != null);

        public Object Asset
        {
            get
            {
                if (IsDisposed)
                {
                    Log.Error("[Spark.Asset]资源租约已释放");
                    return null;
                }

                if (IsValid == false)
                    return null;

                return handle != null ? handle.AssetObject : asset;
            }
        }

        internal AssetLease(AssetHandle handle)
        {
            if (handle.Status == EOperationStatus.Succeeded)
                this.handle = handle;
            else
            {
                Log.Error($"[Spark.Asset]资源加载失败：{handle.GetAssetInfo().AssetPath}，{handle.Error}");
                handle.Dispose();
            }
        }

        internal AssetLease(Object asset, string location)
        {
            if (asset != null)
                this.asset = asset;
            else
                Log.Error($"[Spark.Asset]资源加载失败：{location}");
        }

        protected override void OnDispose()
        {
            if (handle != null && handle.IsValid)
                handle.Dispose();

            asset = null;
        }
    }
}
