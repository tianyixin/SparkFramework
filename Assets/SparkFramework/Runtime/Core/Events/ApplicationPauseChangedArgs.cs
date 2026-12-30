namespace Spark.Runtime.Core
{
    /// <summary>
    /// 应用切换前后台事件参数
    /// </summary>
    public readonly struct ApplicationPauseChangedArgs
    {
        /// <summary>
        /// 是否进入后台
        /// </summary>
        public bool IsPaused { get; }

        public ApplicationPauseChangedArgs(bool isPaused)
        {
            IsPaused = isPaused;
        }
    }
}
