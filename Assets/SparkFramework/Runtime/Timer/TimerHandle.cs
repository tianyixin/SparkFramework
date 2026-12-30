using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Spark.Runtime.Core;
using Spark.Runtime.Logger;
using UnityEngine;

namespace Spark.Runtime.Timer
{
    /// <summary>
    /// 定时器句柄，记录到期时间、触发轮次和暂停状态
    /// </summary>
    internal sealed class TimerHandle : DisposableObject, ITimerHandle
    {
        private readonly TimerSystem owner;
        private readonly ETimerType type;
        private readonly Action<ITimerHandle> callback;
        private readonly double secondInterval;
        private readonly int frameInterval;
        private readonly int maxRound;
        private ETimerState state;
        private double dueTime;
        private int dueFrame;
        private double pausedTime;
        private int pausedFrame;
        private int round;
        private bool isInvoking;

        private UniTaskCompletionSource tcs;
        private Action onCompleted;

        public event Action OnCompleted
        {
            add
            {
                if (state == ETimerState.Stopped)
                    value.Invoke();
                else
                    onCompleted += value;
            }
            remove => onCompleted -= value;
        }

        internal ulong Id { get; }
        internal ushort Version { get; private set; }
        internal ETimerType Type => type;
        internal bool IsRunning => state == ETimerState.Running;
        internal double DueTime => dueTime;
        internal int DueFrame => dueFrame;

        internal TimerHandle(TimerSystem owner, ulong id, ETimerType type, double secondInterval, int frameInterval, double dueTime, int dueFrame, int maxRound,
            Action<ITimerHandle> callback)
        {
            this.owner = owner;
            Id = id;
            this.type = type;
            this.secondInterval = secondInterval;
            this.frameInterval = frameInterval;
            this.dueTime = dueTime;
            this.dueFrame = dueFrame;
            this.maxRound = maxRound;
            this.callback = callback;
            state = ETimerState.Running;
        }

        public void Pause()
        {
            if (state != ETimerState.Running)
                return;

            if (type == ETimerType.Second)
                pausedTime = owner.CurrentTime;
            else
                pausedFrame = owner.CurrentFrame;

            state = ETimerState.Paused;
            Version++;
        }

        public void Resume()
        {
            if (state != ETimerState.Paused)
                return;

            if (type == ETimerType.Second)
                dueTime += owner.CurrentTime - pausedTime;
            else
                dueFrame += owner.CurrentFrame - pausedFrame;

            state = ETimerState.Running;
            Version++;
            if (isInvoking == false)
                owner.Schedule(this);
        }

        public void Cancel()
        {
            if (state == ETimerState.Stopped)
                return;

            IsDisposed = true;
            owner.Unregister(this);
            Complete(ETimerState.Stopped);
            return;

            void Complete(ETimerState state)
            {
                this.state = state;
                var callback = onCompleted;
                var source = tcs;
                onCompleted = null;
                tcs = null;
                try
                {
                    callback?.Invoke();
                }
                finally
                {
                    source?.TrySetResult();
                }
            }
        }

        public UniTask WaitForCompletionAsync(CancellationToken cancellationToken)
        {
            if (state == ETimerState.Stopped)
                return UniTask.CompletedTask;

            tcs ??= new UniTaskCompletionSource();
            return tcs.Task.AttachExternalCancellation(cancellationToken);
        }

        protected override void OnDispose()
        {
            Cancel();
        }

        internal void InvokeCallback(bool advanceDue)
        {
            if (advanceDue)
            {
                if (type == ETimerType.Second)
                    dueTime += secondInterval;
                else
                    dueFrame += frameInterval;
            }

            round++;
            isInvoking = true;
            try
            {
                callback.Invoke(this);
            }
            catch (Exception exception)
            {
                Log.Exception(exception);
            }
            finally
            {
                isInvoking = false;
            }

            if (round >= maxRound)
                Cancel();
        }
    }

    /// <summary>
    /// 定时器的计时单位
    /// </summary>
    internal enum ETimerType
    {
        Second,
        Frame,
    }

    /// <summary>
    /// 定时器的运行、暂停和停止状态
    /// </summary>
    internal enum ETimerState
    {
        Running,
        Paused,
        Stopped,
    }
}