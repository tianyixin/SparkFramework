using UnityEngine;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 指定类型的资源租约
    /// </summary>
    public interface IAssetLease<out T> : IAssetLease where T : Object
    {
        /// <summary>
        /// 资源对象，加载失败时为 null
        /// </summary>
        new T Asset { get; }
    }
}
