using System;
using Spark.Runtime.Core;

namespace Spark.Runtime.Event
{
    /// <summary>
    /// 事件中心，按消息的精确类型订阅和广播
    /// </summary>
    public interface IEventCenter
    {
        /// <summary>
        /// 向全部订阅者广播消息
        /// </summary>
        void Publish<T>(T message) where T : IEvent;

        /// <summary>
        /// 订阅消息，取消或释放句柄即取消订阅
        /// </summary>
        ICancellationHandle Subscribe<T>(Action<T> handler) where T : IEvent;

        /// <summary>
        /// 订阅一次消息
        /// </summary>
        ICancellationHandle SubscribeOnce<T>(Action<T> handler) where T : IEvent;

        /// <summary>
        /// 取消该类型的全部订阅并释放订阅列表
        /// </summary>
        void Unsubscribe<T>() where T : IEvent;

        /// <summary>
        /// 取消该委托在该类型上的全部订阅
        /// </summary>
        void Unsubscribe<T>(Action<T> handler) where T : IEvent;

        /// <summary>
        /// 该类型是否存在有效订阅
        /// </summary>
        bool Exists<T>() where T : IEvent;

        /// <summary>
        /// 该委托在该类型上是否存在有效订阅
        /// </summary>
        bool Exists<T>(Action<T> handler) where T : IEvent;

        /// <summary>
        /// 取消并释放全部订阅
        /// </summary>
        void Clear();
    }
}