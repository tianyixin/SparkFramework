using Spark.Runtime.Core;
using UnityEngine;

namespace Spark.Runtime.Pool
{
    /// <summary>
    /// GameObject 池句柄，释放时销毁池
    /// </summary>
    internal sealed class GameObjectPoolHandle : DisposableObject, IGameObjectPoolHandle
    {
        private readonly GameObjectPool pool;

        public override bool IsDisposed
        {
            get => base.IsDisposed || pool.IsDisposed;
            protected set => base.IsDisposed = value;
        }

        internal GameObjectPoolHandle(GameObjectPool pool)
        {
            this.pool = pool;
        }

        public GameObject Rent(Transform parent = null)
        {
            return pool.Rent(parent);
        }

        public void Return(GameObject instance)
        {
            pool.Return(instance);
        }

        public void Clear()
        {
            pool.Cleanup(Time.realtimeSinceStartupAsDouble, true);
        }

        protected override void OnDispose()
        {
            pool.Dispose();
        }
    }
}
