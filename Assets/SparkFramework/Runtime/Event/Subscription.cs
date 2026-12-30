using System;
using Spark.Runtime.Core;
using Spark.Runtime.Logger;
using Spark.Runtime.Utility;

namespace Spark.Runtime.Event
{
    /// <summary>
    /// 事件订阅句柄
    /// </summary>
    internal sealed class Subscription<T> : DisposableObject, ICancellationHandle where T : IEvent
    {
        private readonly EventChannel<T> channel;
        private bool isCanceled;

        public bool IsOnce { get; }
        public Action<T> Handler { get; }

        public Subscription(EventChannel<T> channel, Action<T> handler, bool isOnce)
        {
            this.channel = channel;
            Handler = handler;
            IsOnce = isOnce;
        }

        public void Cancel()
        {
            if (isCanceled)
            {
                Log.Warning($"[Spark.Event]重复释放订阅：{TypeCache<T>.NiceFullName}");
                return;
            }

            channel.Cancel(this);
        }

        protected override void OnDispose()
        {
            Cancel();
        }

        internal void SetCancelled()
        {
            isCanceled = true;
            IsDisposed = true;
        }
    }
}