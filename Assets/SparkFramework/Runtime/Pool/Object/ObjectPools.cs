using System;
using System.Collections.Generic;
using Spark.Runtime.Core;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using Spark.Runtime.Timer;
using UnityEngine;

namespace Spark.Runtime.Pool
{
    /// <summary>
    /// C# 对象池模块，按键管理对象池并定期清理空闲对象
    /// </summary>
    internal sealed class ObjectPools : Module, IObjectPools
    {
        private PoolCleaner cleaner;

        private readonly Dictionary<string, PoolBase> pools = new Dictionary<string, PoolBase>(StringComparer.Ordinal);

        protected override void OnInit()
        {
            var timerModule = Framework.Get<ITimerModule>();
            cleaner = new PoolCleaner(nameof(ObjectPools), pools.Values, timerModule, Framework.Settings.Pool.ObjectPoolsPerFrame);
            cleaner.Start();
        }

        protected override void OnDispose()
        {
            foreach (var pool in pools.Values)
            {
                pool.Dispose();
            }

            pools.Clear();
            cleaner.Stop();
        }

        public void Create<T>(Func<T> factory, PoolConfig config = null, Action<T> onReturn = null) where T : class
        {
            if (typeof(T).IsAbstract || typeof(T).IsInterface)
                throw new InvalidOperationException($"[Spark.Pool]对象池类型必须是具体类型：{typeof(T).NiceFullName()}");

            Create(typeof(T).FullName, factory, config, onReturn);
        }

        public void Create<T>(string key, Func<T> factory, PoolConfig config = null, Action<T> onReturn = null) where T : class
        {
            config = Framework.Settings.Pool.ResolvePoolConfig(config);
            if (pools.ContainsKey(key))
                throw new InvalidOperationException($"[Spark.Pool]对象池已存在：{key}");

            pools.Add(key, new ObjectPool<T>(factory, config, onReturn));
            Log.Info($"[Spark.Pool]创建对象池：{key}");
        }

        public T Rent<T>(bool createPool = true) where T : class
        {
            var type = typeof(T);
            var key = type.FullName;
            if (pools.TryGetValue(key, out var pool) == false)
            {
                if (createPool == false)
                    return null;

                if (type.IsAbstract || type.GetConstructor(Type.EmptyTypes) == null)
                    throw new InvalidOperationException($"[Spark.Pool]类型缺少无参构造：{type.NiceFullName()}");

                Create(Activator.CreateInstance<T>);
                pool = pools[key];
            }

            return ((ObjectPool<T>)pool).Rent();
        }

        public T Rent<T>(string key) where T : class
        {
            if (pools.TryGetValue(key, out var pool) == false)
                throw new KeyNotFoundException($"[Spark.Pool]对象池不存在：{key}");

            return ((ObjectPool<T>)pool).Rent();
        }

        public void Return<T>(T instance) where T : class
        {
            Return(instance.GetType().FullName, instance);
        }

        public void Return<T>(string key, T instance) where T : class
        {
            if (pools.TryGetValue(key, out var pool))
            {
                pool.ReturnObject(instance);
                return;
            }

            if (instance is IPoolable poolable)
            {
                try
                {
                    poolable.OnReturn();
                }
                catch (Exception exception)
                {
                    Log.Exception(exception);
                }
            }
        }

        public void Clear<T>() where T : class
        {
            Clear(typeof(T).FullName);
        }

        public void Clear(string key)
        {
            if (pools.TryGetValue(key, out var pool))
                pool.Cleanup(Time.realtimeSinceStartupAsDouble, true);
        }

        public void Dispose<T>() where T : class
        {
            Dispose(typeof(T).FullName);
        }

        public void Dispose(string key)
        {
            if (pools.TryGetValue(key, out var pool) == false)
                return;

            pools.Remove(key);
            pool.Dispose();
            Log.Info($"[Spark.Pool]销毁对象池：{key}");
        }

        public void ClearAll()
        {
            cleaner.ClearAll();
        }
    }
}
