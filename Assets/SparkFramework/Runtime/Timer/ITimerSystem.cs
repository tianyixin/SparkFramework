using System;

namespace Spark.Runtime.Timer
{
    /// <summary>
    /// 手动推进的定时器系统
    /// </summary>
    public interface ITimerSystem
    {
        /// <summary>
        /// 延迟指定秒数后回调一次
        /// </summary>
        ITimerHandle SetDelay(float delay, Action<ITimerHandle> callback);

        /// <summary>
        /// 延迟指定帧数后回调一次
        /// </summary>
        ITimerHandle SetDelayFrame(int delay, Action<ITimerHandle> callback);

        /// <summary>
        /// 每隔指定秒数回调，直到取消
        /// </summary>
        ITimerHandle SetRepeat(float interval, Action<ITimerHandle> callback, bool invokeImmediately = false);

        /// <summary>
        /// 每隔指定帧数回调，直到取消
        /// </summary>
        ITimerHandle SetRepeatFrame(int interval, Action<ITimerHandle> callback, bool invokeImmediately = false);

        /// <summary>
        /// 每隔指定秒数回调，达到次数后结束
        /// </summary>
        ITimerHandle SetRepeatTimes(float interval, int repeatCount, Action<ITimerHandle> callback, bool invokeImmediately = false);

        /// <summary>
        /// 每隔指定帧数回调，达到次数后结束
        /// </summary>
        ITimerHandle SetRepeatFrameTimes(int interval, int repeatCount, Action<ITimerHandle> callback, bool invokeImmediately = false);

        /// <summary>
        /// 推进一帧
        /// </summary>
        void Tick(float deltaTime);

        /// <summary>
        /// 取消全部定时器
        /// </summary>
        void StopAll();
    }
}
