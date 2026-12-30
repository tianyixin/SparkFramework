using System;
using System.Collections.Generic;
using System.Linq;
using Spark.Runtime.Asset;
using Spark.Runtime.Core;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using Spark.Runtime.Timer;
using UnityEngine;

namespace Spark.Runtime.Pool
{
    /// <summary>
    /// GameObject 池模块，统一挂载缓存节点并定期清理空闲实例
    /// </summary>
    internal sealed class GameObjectPools : Module, IGameObjectPools
    {
        private Transform root;
        private PoolCleaner cleaner;
        private readonly HashSet<GameObjectPool> pools = new HashSet<GameObjectPool>();

        protected override void OnInit()
        {
            var timerModule = Framework.Get<ITimerModule>();
            root = new GameObject($"[{nameof(GameObjectPools)}]").transform;
            root.SetParent(Framework.Instance.transform, false);
            cleaner = new PoolCleaner(nameof(GameObjectPools), pools, timerModule, Framework.Settings.Pool.GameObjectPoolsPerFrame);
            cleaner.Start();
        }

        protected override void OnDispose()
        {
            foreach (var pool in pools.ToArray())
            {
                pool.Dispose();
            }

            pools.Clear();
            cleaner.Stop();
            root.gameObject.Destroy();
        }

        public IGameObjectPoolHandle Create(GameObjectTemplate template, PrefabPoolConfig poolConfig, Action<GameObject> onReturn = null)
        {
            return Create(template, poolConfig, onReturn, null);
        }

        public IGameObjectPoolHandle Create(GameObjectTemplate template, PoolConfig config, Action<GameObject> onReturn = null)
        {
            return Create(template, config, onReturn, null);
        }

        public void ClearAll()
        {
            cleaner.ClearAll();
        }

        internal IGameObjectPoolHandle Create(GameObjectTemplate template, PrefabPoolConfig poolConfig, Action<GameObject> onReturn, Action onDisposed)
        {
            var config = new PoolConfig(poolConfig.PrewarmCount, poolConfig.MaxCacheCount, poolConfig.MinReserveCount, poolConfig.MinReservePercent, poolConfig.AutoClean, poolConfig.AutoRelease);
            return Create(template, config, onReturn, onDisposed);
        }

        private IGameObjectPoolHandle Create(GameObjectTemplate template, PoolConfig config, Action<GameObject> onReturn, Action onDisposed)
        {
            config = Framework.Settings.Pool.ResolvePoolConfig(config);
            var name = template.prefab.name;
            var pool = new GameObjectPool(template, config, root, onReturn, OnPoolDisposed);
            pools.Add(pool);
            Log.Info($"[Spark.Pool]创建 GameObject 池：{name}");
            return new GameObjectPoolHandle(pool);

            void OnPoolDisposed(GameObjectPool disposedPool)
            {
                pools.Remove(disposedPool);
                Log.Info($"[Spark.Pool]销毁 GameObject 池：{name}");
                onDisposed?.Invoke();
            }
        }
    }
}
