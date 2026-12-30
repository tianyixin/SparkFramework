using System.Collections.Generic;
using System.Linq;
using Spark.Runtime.Core;
using Spark.Runtime.Logger;
using Spark.Runtime.Timer;
using UnityEngine;

namespace Spark.Runtime.Pool
{
    /// <summary>
    /// 分帧轮询清理对象池，低内存时清空全部空闲缓存
    /// </summary>
    internal sealed class PoolCleaner
    {
        private readonly string name;
        private readonly IReadOnlyCollection<PoolBase> pools;
        private readonly ITimerModule timerModule;
        private readonly int perFrame;

        private ITimerHandle roundTimer;
        private ITimerHandle frameTimer;

        internal PoolCleaner(string name, IReadOnlyCollection<PoolBase> pools, ITimerModule timerModule, int perFrame)
        {
            this.name = name;
            this.pools = pools;
            this.perFrame = perFrame;
            this.timerModule = timerModule;
        }

        internal void Start()
        {
            Framework.OnLowMemory += ClearAll;
            StartTimer();
        }

        internal void Stop()
        {
            StopTimer();
            Framework.OnLowMemory -= ClearAll;
        }

        internal void ClearAll()
        {
            Log.Info($"[Spark.Pool]清空对象池空闲实例：{name}");
            StopTimer();
            StartTimer();
            foreach (var pool in pools.ToArray())
            {
                pool.Cleanup(Time.realtimeSinceStartupAsDouble, true);
            }
        }

        private void StartTimer()
        {
            var settings = Framework.Settings.Pool;
            if (settings.EnableAutoCleanup)
                roundTimer = timerModule.SetRepeat(settings.CleanupInterval, OnAutoCleanup, updateType: ETimerUpdateType.Realtime);
        }

        private void StopTimer()
        {
            roundTimer?.Cancel();
            roundTimer = null;
            frameTimer?.Cancel();
            frameTimer = null;
        }

        private void OnAutoCleanup(ITimerHandle handle)
        {
            if (frameTimer != null || pools.Count == 0)
                return;

            Log.Info($"[Spark.Pool]定时清理对象池：{name}");

            var index = 0;
            var targets = pools.ToArray();
            frameTimer = timerModule.SetRepeatFrameTimes(1, targets.Length, OnCleanupFrame);
            return;

            void OnCleanupFrame(ITimerHandle frameHandle)
            {
                var processed = 0;
                try
                {
                    while (index < targets.Length && processed < perFrame)
                    {
                        var pool = targets[index++];
                        if (pool.IsDisposed)
                            continue;

                        pool.Sweep(Time.realtimeSinceStartupAsDouble);
                        processed++;
                    }

                    if (index >= targets.Length)
                    {
                        frameTimer.Cancel();
                        frameTimer = null;
                    }
                }
                catch
                {
                    frameTimer.Cancel();
                    frameTimer = null;
                    throw;
                }
            }
        }
    }
}
