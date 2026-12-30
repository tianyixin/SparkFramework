namespace Spark.Runtime.Timer
{
    /// <summary>
    /// 定时器的驱动方式
    /// </summary>
    public enum ETimerUpdateType
    {
        /// <summary>
        /// 随 Update 推进，受时间缩放影响
        /// </summary>
        Update = 0,

        /// <summary>
        /// 随 FixedUpdate 推进
        /// </summary>
        FixedUpdate,

        /// <summary>
        /// 随 Update 推进，不受时间缩放影响
        /// </summary>
        Realtime,
    }
}
