using System;
using Spark.Runtime.Logger;
using Spark.Runtime.Pool;
using UnityEngine;

namespace Spark.Runtime.ScriptableObject
{
    /// <summary>
    /// 对象池安全检查的启用模式。
    /// </summary>
    public enum EPoolSafetyCheckMode
    {
        Always,
        DevelopmentOnly,
        Disabled
    }

    /// <summary>
    /// 对象池全局配置，时间单位为秒
    /// </summary>
    [Serializable]
    public sealed class PoolSettings
    {
        [SerializeField] private EPoolSafetyCheckMode safetyCheckMode = EPoolSafetyCheckMode.Always;
        [SerializeField] private int maxCacheCount = 128;
        [SerializeField] private PoolConfig defaultPoolConfig = new PoolConfig(0, 16, 0, 0, true, false);
        [SerializeField] private bool autoExpand = true;
        [SerializeField, Range(0, 10)] private int expansionWindowSeconds = 1;
        [SerializeField, Range(1, 10)] private int expansionTriggerCount = 3;
        [SerializeField] private bool enableAutoCleanup = true;
        [SerializeField, Range(0, 300)] private int idleTtlSeconds = 60;
        [SerializeField, Range(0, 600)] private int idlePoolClearSeconds = 120;
        [SerializeField, Range(1, 120)] private int cleanupInterval = 30;
        [SerializeField, Range(1, 32)] private int objectPoolsPerFrame = 10;
        [SerializeField, Range(1, 32)] private int gameObjectPoolsPerFrame = 5;

        public EPoolSafetyCheckMode SafetyCheckMode => safetyCheckMode;
        public int MaxCacheCount => maxCacheCount;
        public PoolConfig DefaultPoolConfig => defaultPoolConfig;
        public bool AutoExpand => autoExpand;
        public int ExpansionWindowSeconds => expansionWindowSeconds;
        public int ExpansionTriggerCount => expansionTriggerCount;
        public bool EnableAutoCleanup => enableAutoCleanup;
        public int IdleTTLSeconds => idleTtlSeconds;
        public int IdlePoolClearSeconds => idlePoolClearSeconds;
        public int CleanupInterval => cleanupInterval;
        public int ObjectPoolsPerFrame => objectPoolsPerFrame;
        public int GameObjectPoolsPerFrame => gameObjectPoolsPerFrame;

        internal bool ShouldCheckSafety => safetyCheckMode == EPoolSafetyCheckMode.Always || (safetyCheckMode == EPoolSafetyCheckMode.DevelopmentOnly && Debug.isDebugBuild);

        internal PoolConfig ResolvePoolConfig(PoolConfig config)
        {
            if (config == null)
                return DefaultPoolConfig;

            if (config.PrewarmCount < 0 || config.MaxCacheCount <= 0 || config.MaxCacheCount > MaxCacheCount || config.PrewarmCount > config.MaxCacheCount
                || config.MinReserveCount < 0 || config.MinReserveCount > config.MaxCacheCount || config.MinReservePercent < 0 || config.MinReservePercent > 100)
            {
                Log.Error("[Spark.Pool]池配置无效，使用全局默认配置");
                return DefaultPoolConfig;
            }

            return config;
        }
    }
}