using System;
using UnityEngine;

namespace Spark.Runtime.Pool
{
    /// <summary>
    /// 单个对象池的配置，未指定时使用全局默认配置
    /// </summary>
    [Serializable]
    public sealed class PoolConfig
    {
        [SerializeField, Range(0, 16)] private int prewarmCount;
        [SerializeField, Range(0, 128)] private int maxCacheCount;
        [SerializeField, Range(0, 32)] private int minReserveCount;
        [SerializeField, Range(0, 100)] private int minReservePercent;

        [SerializeField] private bool autoClean;

        [SerializeField] private bool autoRelease;

        /// <summary>
        /// 创建时预先生成的数量
        /// </summary>
        public int PrewarmCount
        {
            get => prewarmCount;
            init => prewarmCount = value;
        }

        /// <summary>
        /// 最多缓存的空闲数量
        /// </summary>
        public int MaxCacheCount
        {
            get => maxCacheCount;
            init => maxCacheCount = value;
        }

        /// <summary>
        /// 自动清理时至少保留的空闲数量
        /// </summary>
        public int MinReserveCount
        {
            get => minReserveCount;
            init => minReserveCount = value;
        }

        /// <summary>
        /// 自动清理时至少保留的空闲数量占最大缓存数量的百分比
        /// </summary>
        public int MinReservePercent
        {
            get => minReservePercent;
            init => minReservePercent = value;
        }

        /// <summary>
        /// 是否自动清理过期的空闲对象
        /// </summary>
        public bool AutoClean
        {
            get => autoClean;
            init => autoClean = value;
        }

        /// <summary>
        /// 长时间无人使用时是否自动释放整个池，仅用于 GameObject 池
        /// </summary>
        public bool AutoRelease
        {
            get => autoRelease;
            init => autoRelease = value;
        }

        public PoolConfig(int prewarmCount, int maxCacheCount, int minReserveCount, int minReservePercent, bool autoClean, bool autoRelease)
        {
            PrewarmCount = prewarmCount;
            MaxCacheCount = maxCacheCount;
            MinReserveCount = minReserveCount;
            MinReservePercent = minReservePercent;
            AutoClean = autoClean;
            AutoRelease = autoRelease;
        }
    }
}