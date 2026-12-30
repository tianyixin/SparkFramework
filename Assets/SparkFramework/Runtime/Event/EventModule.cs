using System;
using Spark.Runtime.Core;

namespace Spark.Runtime.Event
{
    /// <summary>
    /// 全局事件模块，持有一个全局事件中心
    /// </summary>
    internal sealed class EventModule : Module, IEventModule
    {
        private EventCenter eventCenter;

        protected override void OnInit()
        {
            eventCenter = new EventCenter();
        }

        protected override void OnDispose()
        {
            eventCenter.Dispose();
        }

        public ICancellationHandle Subscribe<T>(Action<T> handler) where T : IEvent
        {
            return eventCenter.Subscribe(handler);
        }

        public ICancellationHandle SubscribeOnce<T>(Action<T> handler) where T : IEvent
        {
            return eventCenter.SubscribeOnce(handler);
        }

        public void Unsubscribe<T>() where T : IEvent
        {
            eventCenter.Unsubscribe<T>();
        }

        public void Unsubscribe<T>(Action<T> handler) where T : IEvent
        {
            eventCenter.Unsubscribe(handler);
        }

        public bool Exists<T>() where T : IEvent
        {
            return eventCenter.Exists<T>();
        }

        public bool Exists<T>(Action<T> handler) where T : IEvent
        {
            return eventCenter.Exists(handler);
        }

        public void Publish<T>(T message) where T : IEvent
        {
            eventCenter.Publish(message);
        }

        public void Clear()
        {
            eventCenter.Clear();
        }
    }
}
