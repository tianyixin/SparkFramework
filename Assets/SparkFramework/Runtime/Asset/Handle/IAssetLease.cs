using Spark.Runtime.Core;
using UnityEngine;
using YooAsset;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 资源租约，释放后归还资源
    /// </summary>
    public interface IAssetLease : IDisposableObject
    {
        /// <summary>
        /// 是否持有可用资源
        /// </summary>
        bool IsValid { get; }

        /// <summary>
        /// 资源对象，加载失败时为 null
        /// </summary>
        Object Asset { get; }
    }
}
