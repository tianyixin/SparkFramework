using System;
using Spark.Runtime.Core;
using Spark.Runtime.Extensions;

namespace Spark.Runtime.Timer
{
    /// <summary>
    /// 定时器模块，按驱动方式分别持有定时器系统
    /// </summary>
    internal sealed class TimerModule : Module, ITimerModule, IUnscaledUpdate, IUpdate, IFixedUpdate
    {
        private TimerSystem updateTimerSystem;
        private TimerSystem fixedTimerSystem;
        private TimerSystem realtimeTimerSystem;

        protected override void OnInit()
        {
            updateTimerSystem = new TimerSystem();
            fixedTimerSystem = new TimerSystem();
            realtimeTimerSystem = new TimerSystem();
            this.AsLoopable().Register();
        }

        protected override void OnDispose()
        {
            updateTimerSystem.StopAll();
            fixedTimerSystem.StopAll();
            realtimeTimerSystem.StopAll();
            this.AsLoopable().Unregister();
        }

        public ITimerHandle SetDelay(float delay, Action<ITimerHandle> callback, ETimerUpdateType updateType = ETimerUpdateType.Update)
        {
            return GetTimerSystem(updateType).SetDelay(delay, callback);
        }

        public ITimerHandle SetDelayFrame(int delay, Action<ITimerHandle> callback, ETimerUpdateType updateType = ETimerUpdateType.Update)
        {
            return GetTimerSystem(updateType).SetDelayFrame(delay, callback);
        }

        public ITimerHandle SetRepeat(float interval, Action<ITimerHandle> callback, bool invokeImmediately = false, ETimerUpdateType updateType = ETimerUpdateType.Update)
        {
            return GetTimerSystem(updateType).SetRepeat(interval, callback, invokeImmediately);
        }

        public ITimerHandle SetRepeatFrame(int interval, Action<ITimerHandle> callback, bool invokeImmediately = false, ETimerUpdateType updateType = ETimerUpdateType.Update)
        {
            return GetTimerSystem(updateType).SetRepeatFrame(interval, callback, invokeImmediately);
        }

        public ITimerHandle SetRepeatTimes(float interval, int repeatCount, Action<ITimerHandle> callback, bool invokeImmediately = false, ETimerUpdateType updateType = ETimerUpdateType.Update)
        {
            return GetTimerSystem(updateType).SetRepeatTimes(interval, repeatCount, callback, invokeImmediately);
        }

        public ITimerHandle SetRepeatFrameTimes(int interval, int repeatCount, Action<ITimerHandle> callback, bool invokeImmediately = false, ETimerUpdateType updateType = ETimerUpdateType.Update)
        {
            return GetTimerSystem(updateType).SetRepeatFrameTimes(interval, repeatCount, callback, invokeImmediately);
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            updateTimerSystem.Tick(deltaTime);
        }

        void IUnscaledUpdate.OnUnscaledUpdate(float deltaTime)
        {
            realtimeTimerSystem.Tick(deltaTime);
        }

        void IFixedUpdate.OnFixedUpdate(float deltaTime)
        {
            fixedTimerSystem.Tick(deltaTime);
        }

        private TimerSystem GetTimerSystem(ETimerUpdateType updateType)
        {
            return updateType switch
            {
                ETimerUpdateType.Update => updateTimerSystem,
                ETimerUpdateType.FixedUpdate => fixedTimerSystem,
                ETimerUpdateType.Realtime => realtimeTimerSystem,
                _ => throw new ArgumentOutOfRangeException(nameof(updateType), "[Spark.Timer]不支持的定时器更新类型"),
            };
        }
    }
}
