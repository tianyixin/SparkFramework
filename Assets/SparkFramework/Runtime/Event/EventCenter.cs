using System;
using System.Collections.Generic;
using Spark.Runtime.Core;
using Spark.Runtime.Utility;

namespace Spark.Runtime.Event
{
    /// <summary>
    /// 事件中心，可作为局部实例使用，释放时取消全部订阅
    /// </summary>
    public sealed class EventCenter : DisposableObject, IEventCenter
    {
        private readonly Dictionary<Type, EventChannel> channels = new Dictionary<Type, EventChannel>(16);

        public ICancellationHandle Subscribe<T>(Action<T> handler) where T : IEvent
        {
            return GetOrCreateChannel<T>().Add(handler, false);
        }

        public ICancellationHandle SubscribeOnce<T>(Action<T> handler) where T : IEvent
        {
            return GetOrCreateChannel<T>().Add(handler, true);
        }

        public void Unsubscribe<T>() where T : IEvent
        {
            if (TryGetChannel<T>(out var channel) == false)
                return;

            channel.Cancel();
            channels.Remove(TypeCache<T>.Type);
        }

        public void Unsubscribe<T>(Action<T> handler) where T : IEvent
        {
            if (TryGetChannel<T>(out var channel))
                channel.Remove(handler);
        }

        public bool Exists<T>() where T : IEvent
        {
            return TryGetChannel<T>(out var channel) && channel.HasActive;
        }

        public bool Exists<T>(Action<T> handler) where T : IEvent
        {
            return TryGetChannel<T>(out var channel) && channel.Contains(handler);
        }

        public void Publish<T>(T message) where T : IEvent
        {
            if (TryGetChannel<T>(out var channel))
                channel.Publish(message);
        }

        public void Clear()
        {
            foreach (var channel in channels.Values)
            {
                channel.Cancel();
            }

            channels.Clear();
        }

        protected override void OnDispose()
        {
            Clear();
        }

        private EventChannel<T> GetOrCreateChannel<T>() where T : IEvent
        {
            if (TryGetChannel<T>(out var channel))
                return channel;

            channel = new EventChannel<T>();
            channels.Add(TypeCache<T>.Type, channel);
            return channel;
        }

        private bool TryGetChannel<T>(out EventChannel<T> channel) where T : IEvent
        {
            if (TypeCache<T>.IsSealed == false)
                throw new InvalidOperationException($"[Spark.Event]消息类型必须是结构体或密封类：{TypeCache<T>.NiceFullName}");

            var found = channels.TryGetValue(TypeCache<T>.Type, out var value);
            channel = (EventChannel<T>)value;
            return found;
        }
    }
}
