using Spark.Runtime.UI;
using UnityEditor;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// 扫描得到的界面预制体及其可编辑配置。
    /// </summary>
    internal sealed record UIPrefabEntry
    {
        public string Guid { get; init; }
        public string Path { get; init; }
        public string Name { get; init; }
        public string ClassName { get; init; }
        public string Kind { get; init; }
        public MonoScript Script { get; init; }
        public long ViewId { get; init; }
        public long PoolId { get; init; }
        public bool Ambiguous { get; init; }
        public EUILayer Layer { get; init; }
        public int Order { get; init; }
        public bool HasPool { get; init; }
        public bool Pooled { get; init; }
        public int PreloadCount { get; init; }
        public int MaxCount { get; init; }
        public int MinKeepCount { get; init; }
        public int MinKeepPercent { get; init; }
        public bool AutoCleanup { get; init; }
        public bool AutoRelease { get; init; }
        public EUIComponentState SafeArea { get; init; }
        public EUIComponentState Animation { get; init; }
        public EUIComponentState Mask { get; init; }
        public string Issue { get; init; }
    }

    /// <summary>
    /// 安全区、动画或遮罩的实际配置状态。
    /// </summary>
    internal enum EUIComponentState
    {
        NotApplicable,
        Off,
        Valid,
        Missing,
        MissingComponent,
        MissingAnimation
    }
}
