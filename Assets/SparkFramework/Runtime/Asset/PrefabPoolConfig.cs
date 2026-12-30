using UnityEngine;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 预制体的对象池配置
    /// </summary>
    public sealed class PrefabPoolConfig : MonoBehaviour
    {
        [Header("自动池化")] public bool AutoPool = true;
        [Header("自动清理空闲对象")] public bool AutoClean = true;
        [Header("自动释放空闲池")] public bool AutoRelease = true;
        [Header("预热数量"), Range(0, 16)] public int PrewarmCount = 0;
        [Header("最大缓存数量"), Range(0, 128)] public int MaxCacheCount = 16;
        [Header("最小保留数量"), Range(0, 32)] public int MinReserveCount = 1;
        [Header("最小保留百分比"), Range(0, 100)] public int MinReservePercent = 10;
    }
}