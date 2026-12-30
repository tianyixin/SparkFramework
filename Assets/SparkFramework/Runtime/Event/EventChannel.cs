using System;
using System.Collections.Generic;
using Spark.Runtime.Core;
using Spark.Runtime.Logger;
using Spark.Runtime.Utility;

namespace Spark.Runtime.Event
{
    /// <summary>
    /// 单个消息类型的订阅列表基类
    /// </summary>
    internal abstract class EventChannel
    {
        /// <summary>
        /// 取消全部订阅
        /// </summary>
        public abstract void Cancel();
    }

    /// <summary>
    /// 单个消息类型的订阅列表，派发中取消的订阅在派发结束后统一移除
    /// </summary>
    internal sealed class EventChannel<T> : EventChannel where T : IEvent
    {
        private static readonly Predicate<Subscription<T>> IsCancelled = subscription => subscription.IsDisposed;

        private readonly List<Subscription<T>> subscriptions = new List<Subscription<T>>();
        private int activeCount;
        private bool isPublishing;
        private bool hasCancelled;

        public bool HasActive => activeCount > 0;

        public ICancellationHandle Add(Action<T> handler, bool isOnce)
        {
            var subscription = new Subscription<T>(this, handler, isOnce);
            subscriptions.Add(subscription);
            activeCount++;
            return subscription;
        }

        public bool Contains(Action<T> handler)
        {
            foreach (var subscription in subscriptions)
            {
                if (subscription.IsDisposed == false && subscription.Handler == handler)
                    return true;
            }

            return false;
        }

        public void Publish(T message)
        {
            if (isPublishing)
                throw new InvalidOperationException($"[Spark.Event]派发中不能再次发布同类型消息：{TypeCache<T>.NiceFullName}");

            // 只遍历派发开始时已有的订阅，派发中新增的订阅追加在末尾，本次不回调
            isPublishing = true;
            var count = subscriptions.Count;
            for (var i = 0; i < count; i++)
            {
                var subscription = subscriptions[i];
                // 派发中已取消的订阅不再回调
                if (subscription.IsDisposed)
                    continue;

                // 单次订阅在回调前取消，回调抛出异常也不会再次触发
                if (subscription.IsOnce)
                    Cancel(subscription);

                try
                {
                    subscription.Handler.Invoke(message);
                }
                catch (Exception exception)
                {
                    Log.Exception(exception);
                }
            }

            isPublishing = false;
            if (hasCancelled)
            {
                hasCancelled = false;
                subscriptions.RemoveAll(IsCancelled);
            }
        }

        /// <summary>
        /// 取消单个订阅，派发中只标记，派发结束后再移除
        /// </summary>
        public void Cancel(Subscription<T> subscription)
        {
            subscription.SetCancelled();
            activeCount--;
            if (isPublishing)
                hasCancelled = true;
            else
                subscriptions.Remove(subscription);
        }

        /// <summary>
        /// 取消该委托的全部订阅
        /// </summary>
        public void Remove(Action<T> handler)
        {
            var removed = false;
            foreach (var subscription in subscriptions)
            {
                if (subscription.IsDisposed || subscription.Handler != handler)
                    continue;

                subscription.SetCancelled();
                activeCount--;
                removed = true;
            }

            if (removed == false)
                return;

            if (isPublishing)
                hasCancelled = true;
            else
                subscriptions.RemoveAll(IsCancelled);
        }

        public override void Cancel()
        {
            foreach (var subscription in subscriptions)
            {
                subscription.SetCancelled();
            }

            activeCount = 0;
            if (isPublishing)
                hasCancelled = true;
            else
                subscriptions.Clear();
        }
    }
}
