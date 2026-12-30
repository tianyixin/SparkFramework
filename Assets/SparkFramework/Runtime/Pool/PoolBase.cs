using System;
using System.Collections.Generic;
using Spark.Runtime.Core;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using UnityEngine;

namespace Spark.Runtime.Pool
{
    /// <summary>
    /// 对象池基类，负责容量扩展和空闲缓存清理
    /// </summary>
    internal abstract class PoolBase : DisposableObject
    {
        internal readonly PoolConfig Config;
        private readonly Queue<double> fullReturns = new Queue<double>();

        private bool expanded;
        protected double lastOperationTime;
        protected List<CachedItem> cachedItems;

        protected int MaxCacheCount { get; private set; }

        protected PoolBase(PoolConfig config)
        {
            Config = config;
            MaxCacheCount = Config.MaxCacheCount;
            lastOperationTime = Time.realtimeSinceStartupAsDouble;
        }

        internal abstract void ReturnObject(object instance);

        internal virtual void Sweep(double now)
        {
            if (Config.AutoClean)
                Cleanup(now);
        }

        internal void Cleanup(double now, bool forceClear = false)
        {
            if (IsDisposed)
                return;

            var settings = Framework.Settings.Pool;
            if (forceClear || now - lastOperationTime >= settings.IdlePoolClearSeconds)
            {
                RemoveCache(cachedItems.Count);
                return;
            }

            var reserve = Math.Max(Config.MinReserveCount, (int)Math.Floor(MaxCacheCount * Config.MinReservePercent / 100f));
            var removable = Math.Max(0, cachedItems.Count - reserve);
            var expired = 0;
            while (expired < removable && now - cachedItems[expired].CachedAt >= settings.IdleTTLSeconds)
            {
                expired++;
            }

            if (expired > 0)
                RemoveCache(expired);
        }

        protected virtual void OnRemoveItem(int count)
        {
        }

        protected void RemoveCache(int count)
        {
            OnRemoveItem(count);
            cachedItems.RemoveRange(0, count);
        }

        protected void UpdateCapacity()
        {
            var settings = Framework.Settings.Pool;
            if (settings.AutoExpand == false || expanded || MaxCacheCount >= settings.MaxCacheCount || cachedItems.Count < MaxCacheCount)
                return;

            while (fullReturns.Count > 0 && fullReturns.Peek() < lastOperationTime - settings.ExpansionWindowSeconds)
            {
                fullReturns.Dequeue();
            }

            fullReturns.Enqueue(lastOperationTime);
            if (fullReturns.Count < settings.ExpansionTriggerCount)
                return;

            var target = (long)MaxCacheCount * 2;
            if (target > settings.MaxCacheCount)
                Log.Warning($"[Spark.Pool]池扩容容量 {target} 超过硬上限，截断为 {settings.MaxCacheCount}");

            MaxCacheCount = (int)Math.Min(target, settings.MaxCacheCount);
            expanded = true;
            fullReturns.Clear();
        }

        /// <summary>
        /// 缓存中的实例及其入池时间
        /// </summary>
        internal readonly struct CachedItem
        {
            public object Instance { get; }
            public double CachedAt { get; }

            public CachedItem(object instance, double cachedAt)
            {
                Instance = instance;
                CachedAt = cachedAt;
            }
        }
    }
}
