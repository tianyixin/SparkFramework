using System;
using Spark.Runtime.Extensions;
using Spark.Runtime.Pool;
using UnityEngine;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 记录实例来源，用于归还到池或释放资源
    /// </summary>
    public sealed class InstanceTracker : MonoBehaviour
    {
        internal IAssetLease assetLease;
        internal WeakReference<GameObjectPool> poolRef;

        /// <summary>
        /// 归还或销毁实例
        /// </summary>
        public void Release()
        {
            if (poolRef != null && poolRef.TryGetTarget(out var pool))
                pool.Return(gameObject);
            else
            {
                if (gameObject.GetComponent<IPoolable>() is { } poolable)
                    poolable.OnReturn();
                gameObject.Destroy();
            }
        }

        internal void Bind(IAssetLease assetLease)
        {
            poolRef = null;
            this.assetLease = assetLease;
        }

        internal void Bind(GameObjectPool pool)
        {
            assetLease = null;
            poolRef = new WeakReference<GameObjectPool>(pool);
        }

        private void OnDestroy()
        {
            if (poolRef != null && poolRef.TryGetTarget(out var pool))
                pool.OnInstanceDestroyed(gameObject);
            assetLease?.Dispose();
            assetLease = null;
            poolRef = null;
        }
    }
}