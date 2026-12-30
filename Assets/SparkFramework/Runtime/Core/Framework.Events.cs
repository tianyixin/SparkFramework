using System;

namespace Spark.Runtime.Core
{
    public sealed partial class Framework
    {
        /// <summary>
        /// Stage 切换完成时触发
        /// </summary>
        public static event Action<StageSwitchedArgs> OnStageChanged;

        /// <summary>
        /// 应用切换前后台时触发，WebGL 上由页面焦点变化触发
        /// </summary>
        public static event Action<ApplicationPauseChangedArgs> OnApplicationPauseChanged;

        /// <summary>
        /// 应用退出时触发
        /// </summary>
        public static event Action OnApplicationQuitting;

        /// <summary>
        /// 系统内存不足时触发
        /// </summary>
        public static event Action OnLowMemory;
    }
}
