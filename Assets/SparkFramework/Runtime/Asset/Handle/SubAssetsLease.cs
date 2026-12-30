using System;
using System.Collections.Generic;
using Spark.Runtime.Core;
using Spark.Runtime.Logger;
using YooAsset;
using Object = UnityEngine.Object;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 子资源租约，持有 YooAsset 子资源句柄，释放时归还
    /// </summary>
    internal sealed class SubAssetsLease : DisposableObject, ISubAssetsLease
    {
        private readonly SubAssetsHandle handle;

        public bool IsValid => IsDisposed == false && handle != null && handle.IsValid;

        public IReadOnlyList<Object> SubAssets
        {
            get
            {
                if (IsDisposed)
                {
                    Log.Error("[Spark.Asset]子资源租约已释放");
                    return Array.Empty<Object>();
                }

                return IsValid ? handle.SubAssetObjects : Array.Empty<Object>();
            }
        }

        internal SubAssetsLease(SubAssetsHandle handle)
        {
            if (handle.Status == EOperationStatus.Succeeded)
                this.handle = handle;
            else
            {
                Log.Error($"[Spark.Asset]子资源加载失败：{handle.GetAssetInfo().AssetPath}，{handle.Error}");
                handle.Dispose();
            }
        }

        public Object GetSubAsset(string assetName)
        {
            return GetSubAsset<Object>(assetName);
        }

        public T GetSubAsset<T>(string assetName) where T : Object
        {
            if (IsDisposed)
            {
                Log.Error("[Spark.Asset]子资源租约已释放");
                return null;
            }

            return IsValid ? handle.GetSubAssetObject<T>(assetName) : null;
        }

        protected override void OnDispose()
        {
            if (handle != null && handle.IsValid)
                handle.Dispose();
        }
    }
}