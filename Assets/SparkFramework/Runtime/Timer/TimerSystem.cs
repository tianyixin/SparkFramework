using System;
using System.Collections.Generic;
using System.Linq;

namespace Spark.Runtime.Timer
{
    /// <summary>
    /// 定时器系统，按秒和按帧分别用优先队列调度定时器
    /// </summary>
    internal sealed class TimerSystem : ITimerSystem
    {
        private ulong nextTimerId = 1;

        private readonly Dictionary<ulong, TimerHandle> timers = new Dictionary<ulong, TimerHandle>();
        private readonly PriorityQueue<TimerNode, (double DueTime, ulong Id)> secondQueue = new PriorityQueue<TimerNode, (double DueTime, ulong Id)>();
        private readonly PriorityQueue<TimerNode, (int DueFrame, ulong Id)> frameQueue = new PriorityQueue<TimerNode, (int DueFrame, ulong Id)>();
        private readonly List<TimerNode> pendingNodes = new List<TimerNode>();
        private double currentTime;
        private int currentFrame;
        private bool isTicking;

        internal double CurrentTime => currentTime;
        internal int CurrentFrame => currentFrame;

        #region Public

        public ITimerHandle SetDelay(float delay, Action<ITimerHandle> callback)
        {
            if (delay < 0f)
                throw new ArgumentOutOfRangeException(nameof(delay), "[Spark.Timer]延迟不能为负数");

            return CreateTimer(ETimerType.Second, delay, 0, 1, callback, false);
        }

        public ITimerHandle SetDelayFrame(int delay, Action<ITimerHandle> callback)
        {
            if (delay < 0)
                throw new ArgumentOutOfRangeException(nameof(delay), "[Spark.Timer]延迟不能为负数");

            return CreateTimer(ETimerType.Frame, 0d, delay, 1, callback, false);
        }

        public ITimerHandle SetRepeat(float interval, Action<ITimerHandle> callback, bool invokeImmediately = false)
        {
            if (interval <= 0f)
                throw new ArgumentOutOfRangeException(nameof(interval), "[Spark.Timer]循环间隔必须大于 0");

            return CreateTimer(ETimerType.Second, interval, 0, int.MaxValue, callback, invokeImmediately);
        }

        public ITimerHandle SetRepeatFrame(int interval, Action<ITimerHandle> callback, bool invokeImmediately = false)
        {
            if (interval <= 0)
                throw new ArgumentOutOfRangeException(nameof(interval), "[Spark.Timer]循环间隔必须大于 0");

            return CreateTimer(ETimerType.Frame, 0d, interval, int.MaxValue, callback, invokeImmediately);
        }

        public ITimerHandle SetRepeatTimes(float interval, int repeatCount, Action<ITimerHandle> callback, bool invokeImmediately = false)
        {
            if (interval <= 0f)
                throw new ArgumentOutOfRangeException(nameof(interval), "[Spark.Timer]循环间隔必须大于 0");
            if (repeatCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(repeatCount), "[Spark.Timer]重复次数必须大于 0");

            return CreateTimer(ETimerType.Second, interval, 0, repeatCount, callback, invokeImmediately);
        }

        public ITimerHandle SetRepeatFrameTimes(int interval, int repeatCount, Action<ITimerHandle> callback, bool invokeImmediately = false)
        {
            if (interval <= 0)
                throw new ArgumentOutOfRangeException(nameof(interval), "[Spark.Timer]循环间隔必须大于 0");
            if (repeatCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(repeatCount), "[Spark.Timer]重复次数必须大于 0");

            return CreateTimer(ETimerType.Frame, 0d, interval, repeatCount, callback, invokeImmediately);
        }

        public void Tick(float deltaTime)
        {
            isTicking = true;
            try
            {
                currentTime += deltaTime;
                currentFrame++;
                ProcessSecondQueue();
                ProcessFrameQueue();
                FlushPendingNodes();
            }
            finally
            {
                isTicking = false;
            }
        }

        public void StopAll()
        {
            var handles = timers.Values.ToArray();
            foreach (var handle in handles)
            {
                handle.Cancel();
            }

            timers.Clear();
            secondQueue.Clear();
            frameQueue.Clear();
            pendingNodes.Clear();
        }

        #endregion

        internal void Schedule(TimerHandle timer)
        {
            if (timer.IsRunning == false)
                return;

            var node = new TimerNode(timer.Id, timer.Version);
            if (isTicking)
            {
                pendingNodes.Add(node);
                return;
            }

            Enqueue(timer, node);
        }

        internal void Unregister(TimerHandle timer)
        {
            timers.Remove(timer.Id);
        }

        private TimerHandle CreateTimer(ETimerType type, double secondInterval, int frameInterval, int maxRound, Action<ITimerHandle> callback, bool invokeImmediately)
        {
            var id = nextTimerId++;
            var timer = new TimerHandle(this, id, type, secondInterval, frameInterval, currentTime + secondInterval, currentFrame + frameInterval,
                maxRound, callback);
            timers.Add(id, timer);

            if (invokeImmediately)
                timer.InvokeCallback(false);

            Schedule(timer);
            return timer;
        }

        private void ProcessSecondQueue()
        {
            while (secondQueue.TryPeek(out _, out var priority) && priority.DueTime <= currentTime)
            {
                var node = secondQueue.Dequeue();
                if (TryGetValidTimer(node, out var timer) == false)
                    continue;

                timer.InvokeCallback(true);
                Enqueue(timer);
            }
        }

        private void ProcessFrameQueue()
        {
            while (frameQueue.TryPeek(out _, out var priority) && priority.DueFrame <= currentFrame)
            {
                var node = frameQueue.Dequeue();
                if (TryGetValidTimer(node, out var timer) == false)
                    continue;

                timer.InvokeCallback(true);
                Enqueue(timer);
            }
        }

        private void FlushPendingNodes()
        {
            foreach (var node in pendingNodes)
            {
                if (TryGetValidTimer(node, out var timer))
                    Enqueue(timer, node);
            }

            pendingNodes.Clear();
        }

        private bool TryGetValidTimer(TimerNode node, out TimerHandle timer)
        {
            if (timers.TryGetValue(node.Id, out timer) == false)
                return false;

            return timer.Version == node.Version && timer.IsRunning;
        }

        private void Enqueue(TimerHandle timer)
        {
            if (timer.IsRunning)
                Enqueue(timer, new TimerNode(timer.Id, timer.Version));
        }

        private void Enqueue(TimerHandle timer, TimerNode node)
        {
            if (timer.Type == ETimerType.Second)
                secondQueue.Enqueue(node, (timer.DueTime, timer.Id));
            else
                frameQueue.Enqueue(node, (timer.DueFrame, timer.Id));
        }
    }

    /// <summary>
    /// 定时器在队列中的节点，版本不一致时视为失效
    /// </summary>
    internal readonly struct TimerNode
    {
        public ulong Id { get; }
        public ushort Version { get; }

        public TimerNode(ulong id, ushort version)
        {
            Id = id;
            Version = version;
        }
    }
}