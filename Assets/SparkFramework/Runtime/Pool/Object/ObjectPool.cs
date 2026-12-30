using System;
using System.Collections.Generic;
using Spark.Runtime.Core;
using Spark.Runtime.Logger;
using UnityEngine;

namespace Spark.Runtime.Pool
{
    /// <summary>
    /// C# 对象池，按需创建对象并缓存归还的对象
    /// </summary>
    internal sealed class ObjectPool<T> : PoolBase where T : class
    {
        private Func<T> factory;
        private Action<T> onReturn;

        internal ObjectPool(Func<T> factory, PoolConfig config, Action<T> onReturn) : base(config)
        {
            this.factory = factory;
            this.onReturn = onReturn;
            cachedItems = new List<CachedItem>(Config.PrewarmCount);
            for (var i = 0; i < Config.PrewarmCount; i++)
            {
                var instance = factory.Invoke();
                cachedItems.Add(new CachedItem(instance, Time.realtimeSinceStartupAsDouble));
            }
        }

        public T Rent()
        {
            if (IsDisposed)
            {
                Log.Error("[Spark.Pool]对象池已释放");
                return null;
            }

            T instance;
            if (cachedItems.Count > 0)
            {
                var index = cachedItems.Count - 1;
                instance = cachedItems[index].Instance as T;
                cachedItems.RemoveAt(index);
            }
            else
                instance = factory.Invoke();

            lastOperationTime = Time.realtimeSinceStartupAsDouble;
            return instance;
        }

        public void Return(T instance)
        {
            if (IsDisposed)
            {
                Log.Error("[Spark.Pool]对象池已释放");
                if (instance is IPoolable poolable)
                    poolable.OnReturn();
                return;
            }

            if (Framework.Settings.Pool.ShouldCheckSafety)
            {
                foreach (var entry in cachedItems)
                {
                    if (ReferenceEquals(entry.Instance, instance))
                    {
                        Log.Error("[Spark.Pool]对象已在池缓存中，忽略重复归还");
                        return;
                    }
                }
            }

            InvokeReturnCallback(instance);
            lastOperationTime = Time.realtimeSinceStartupAsDouble;
            UpdateCapacity();
            if (cachedItems.Count < MaxCacheCount)
                cachedItems.Add(new CachedItem(instance, lastOperationTime));
        }

        internal override void ReturnObject(object instance)
        {
            Return((T)instance);
        }

        protected override void OnDispose()
        {
            RemoveCache(cachedItems.Count);
            factory = null;
            onReturn = null;
        }

        private void InvokeReturnCallback(T instance)
        {
            try
            {
                if (onReturn != null)
                    onReturn.Invoke(instance);
                else if (instance is IPoolable poolable)
                    poolable.OnReturn();
                else
                    Log.Error("[Spark.Pool]对象缺少归还回调");
            }
            catch (Exception exception)
            {
                Log.Exception(exception);
            }
        }
    }
}