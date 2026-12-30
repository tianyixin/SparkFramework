using System;

namespace Spark.Runtime.Timer
{
    /// <summary>
    /// 定时器模块，提供随 Update、FixedUpdate 或真实时间推进的定时器
    /// </summary>
    public interface ITimerModule
    {
        /// <summary>
        /// 延迟指定秒数后回调一次
        /// </summary>
        ITimerHandle SetDelay(float delay, Action<ITimerHandle> callback, ETimerUpdateType updateType = ETimerUpdateType.Update);

        /// <summary>
        /// 延迟指定帧数后回调一次
        /// </summary>
        ITimerHandle SetDelayFrame(int delay, Action<ITimerHandle> callback, ETimerUpdateType updateType = ETimerUpdateType.Update);

        /// <summary>
        /// 每隔指定秒数回调，直到取消
        /// </summary>
        ITimerHandle SetRepeat(float interval, Action<ITimerHandle> callback, bool invokeImmediately = false, ETimerUpdateType updateType = ETimerUpdateType.Update);

        /// <summary>
        /// 每隔指定帧数回调，直到取消
        /// </summary>
        ITimerHandle SetRepeatFrame(int interval, Action<ITimerHandle> callback, bool invokeImmediately = false, ETimerUpdateType updateType = ETimerUpdateType.Update);

        /// <summary>
        /// 每隔指定秒数回调，达到次数后结束
        /// </summary>
        ITimerHandle SetRepeatTimes(float interval, int repeatCount, Action<ITimerHandle> callback, bool invokeImmediately = false, ETimerUpdateType updateType = ETimerUpdateType.Update);

        /// <summary>
        /// 每隔指定帧数回调，达到次数后结束
        /// </summary>
        ITimerHandle SetRepeatFrameTimes(int interval, int repeatCount, Action<ITimerHandle> callback, bool invokeImmediately = false, ETimerUpdateType updateType = ETimerUpdateType.Update);
    }
}
