using Spark.Runtime.Core;
using Spark.Runtime.Logger;
using UnityEngine;
using YooAsset;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 单个子资源租约，持有 YooAsset 子资源句柄，释放时归还
    /// </summary>
    internal sealed class SubAssetLease<T> : DisposableObject, IAssetLease<T> where T : Object
    {
        private readonly SubAssetsHandle handle;
        private T asset;

        public bool IsValid => IsDisposed == false && asset != null && handle.IsValid;

        Object IAssetLease.Asset => Asset;

        public T Asset
        {
            get
            {
                if (IsDisposed)
                {
                    Log.Error("[Spark.Asset]资源租约已释放");
                    return null;
                }

                return IsValid ? asset : null;
            }
        }

        internal SubAssetLease(SubAssetsHandle handle, string subAssetName)
        {
            if (handle.Status != EOperationStatus.Succeeded)
            {
                Log.Error($"[Spark.Asset]子资源加载失败：{handle.GetAssetInfo().AssetPath}，{handle.Error}");
                handle.Dispose();
                return;
            }

            asset = handle.GetSubAssetObject<T>(subAssetName);
            if (asset == null)
            {
                Log.Error($"[Spark.Asset]子资源不存在：{handle.GetAssetInfo().AssetPath}，{subAssetName}");
                handle.Dispose();
                return;
            }

            this.handle = handle;
        }

        protected override void OnDispose()
        {
            if (handle != null && handle.IsValid)
                handle.Dispose();

            asset = null;
        }
    }
}
