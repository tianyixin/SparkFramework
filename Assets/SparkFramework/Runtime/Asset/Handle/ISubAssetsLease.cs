using System.Collections.Generic;
using Spark.Runtime.Core;
using UnityEngine;
using YooAsset;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 子资源租约，释放后归还资源
    /// </summary>
    public interface ISubAssetsLease : IDisposableObject
    {
        /// <summary>
        /// 是否持有可用资源
        /// </summary>
        bool IsValid { get; }

        /// <summary>
        /// 全部子资源，加载失败时为空
        /// </summary>
        IReadOnlyList<Object> SubAssets { get; }

        /// <summary>
        /// 按名称获取子资源，不存在时为 null
        /// </summary>
        Object GetSubAsset(string assetName);

        /// <summary>
        /// 按名称获取子资源，不存在时为 null
        /// </summary>
        T GetSubAsset<T>(string assetName) where T : Object;
    }
}