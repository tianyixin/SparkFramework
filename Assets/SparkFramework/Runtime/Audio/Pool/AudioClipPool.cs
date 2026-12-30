using System;
using System.Collections.Generic;
using Spark.Runtime.Asset;
using Spark.Runtime.Core;
using Spark.Runtime.Logger;
using Spark.Runtime.Timer;
using UnityEngine;
using AudioSettings = Spark.Runtime.ScriptableObject.AudioSettings;

namespace Spark.Runtime.Audio
{
    /// <summary>
    /// 声音片段缓存，记录每个片段的播放占用
    /// </summary>
    internal sealed class AudioClipPool : DisposableObject
    {
        private readonly Dictionary<string, CachedItem> cachedItems = new Dictionary<string, CachedItem>(StringComparer.Ordinal);

        private readonly List<string> idleClips = new List<string>();
        private readonly ITimerHandle cleanupTimer;

        internal AudioClipPool(AudioSettings setting)
        {
            var interval = setting.CleanupInterval;
            var idleClearSeconds = setting.CacheIdleClearSeconds;
            if (interval > 0 && idleClearSeconds > 0)
            {
                var timerModule = Framework.Get<ITimerModule>();
                cleanupTimer = timerModule.SetRepeat(interval, OnAutoCleanup, updateType: ETimerUpdateType.Realtime);
            }

            Framework.OnLowMemory += OnLowMemory;
            Log.Info("[Spark.Audio]创建声音片段池");
            return;

            void OnAutoCleanup(ITimerHandle handle)
            {
                Log.Info("[Spark.Audio]定时清理声音片段池");
                ClearUnused(idleClearSeconds);
            }
        }

        internal bool TryGetCache(string clipKey, out AudioClip clip)
        {
            if (cachedItems.TryGetValue(clipKey, out var cachedItem) == false)
            {
                clip = null;
                return false;
            }

            cachedItem.RefCount++;
            clip = cachedItem.Lease.Asset;
            return true;
        }

        internal AudioClip ClipLoaded(string clipKey, IAssetLease<AudioClip> lease)
        {
            if (TryGetCache(clipKey, out var clip))
            {
                lease.Dispose();
                return clip;
            }

            cachedItems.Add(clipKey, new CachedItem(lease));
            return lease.Asset;
        }

        internal void Return(string clipKey)
        {
            var cachedItem = cachedItems[clipKey];
            cachedItem.RefCount--;
            if (cachedItem.RefCount == 0)
                cachedItem.CachedAt = Time.realtimeSinceStartupAsDouble;
        }

        internal void ClearUnused(int idleSeconds = 0)
        {
            var offset = Time.realtimeSinceStartupAsDouble - idleSeconds;
            foreach (var (clipKey, cachedItem) in cachedItems)
            {
                if (cachedItem.RefCount == 0 && cachedItem.CachedAt <= offset)
                    idleClips.Add(clipKey);
            }

            foreach (var clipKey in idleClips)
            {
                cachedItems.Remove(clipKey, out var cachedItem);
                cachedItem.Lease.Dispose();
            }

            idleClips.Clear();
        }

        private void OnLowMemory()
        {
            ClearUnused();
        }

        protected override void OnDispose()
        {
            Framework.OnLowMemory -= OnLowMemory;
            cleanupTimer?.Cancel();
            foreach (var cachedItem in cachedItems.Values)
            {
                cachedItem.Lease.Dispose();
            }

            cachedItems.Clear();
            Log.Info("[Spark.Audio]销毁声音片段池");
        }

        /// <summary>
        /// 缓存的片段及其占用信息
        /// </summary>
        private sealed class CachedItem
        {
            internal IAssetLease<AudioClip> Lease { get; }
            internal int RefCount { get; set; } = 1;
            internal double CachedAt { get; set; }

            internal CachedItem(IAssetLease<AudioClip> lease)
            {
                Lease = lease;
            }
        }
    }
}
