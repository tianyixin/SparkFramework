using System;
using Spark.Runtime.Asset;
using UnityEngine;

namespace Spark.Runtime.Pool
{
    /// <summary>
    /// GameObject 池模块，按模板创建可租借和归还实例的池
    /// </summary>
    public interface IGameObjectPools
    {
        /// <summary>
        /// 按预制体池配置创建池，模板由池接管
        /// </summary>
        IGameObjectPoolHandle Create(GameObjectTemplate template, PrefabPoolConfig poolConfig, Action<GameObject> onReturn = null);

        /// <summary>
        /// 按池配置创建池，模板由池接管
        /// </summary>
        IGameObjectPoolHandle Create(GameObjectTemplate template, PoolConfig config, Action<GameObject> onReturn = null);

        /// <summary>
        /// 清空所有池的空闲实例
        /// </summary>
        void ClearAll();
    }
}
