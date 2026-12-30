using Spark.Runtime.Core;
using UnityEngine;

namespace Spark.Runtime.Pool
{
    /// <summary>
    /// GameObject 池句柄，释放后销毁整个池
    /// </summary>
    public interface IGameObjectPoolHandle : IDisposableObject
    {
        /// <summary>
        /// 租借实例，未指定父节点时放到当前活动场景
        /// </summary>
        GameObject Rent(Transform parent = null);

        /// <summary>
        /// 归还实例，池已释放时直接销毁
        /// </summary>
        void Return(GameObject instance);

        /// <summary>
        /// 清空空闲实例
        /// </summary>
        void Clear();
    }
}
