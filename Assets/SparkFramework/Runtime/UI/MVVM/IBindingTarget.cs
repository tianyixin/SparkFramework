using R3;

namespace Spark.Runtime.UI.MVVM
{
    /// <summary>
    /// 绑定目标，数据上下文清空时可重置
    /// </summary>
    public interface IBindingTarget
    {
        /// <summary>
        /// 数据上下文清空时重置目标
        /// </summary>
        void Reset();
    }

    /// <summary>
    /// 可写入的绑定目标
    /// </summary>
    public interface IWriteBindingTarget<T> : IBindingTarget
    {
        /// <summary>
        /// 写入值，不触发控件自身的变化事件
        /// </summary>
        void Write(T value);
    }

    /// <summary>
    /// 可监听变化的绑定目标
    /// </summary>
    public interface IChangeBindingTarget<T> : IBindingTarget
    {
        /// <summary>
        /// 用户操作引起的值变化
        /// </summary>
        Observable<T> Changes { get; }
    }

    /// <summary>
    /// 可写入且可监听变化的绑定目标
    /// </summary>
    public interface IPropertyBindingTarget<T> : IWriteBindingTarget<T>, IChangeBindingTarget<T>
    {
    }

    /// <summary>
    /// 触发命令的绑定事件
    /// </summary>
    public interface IBindingEvent<T>
    {
        /// <summary>
        /// 事件流
        /// </summary>
        Observable<T> Events { get; }
    }
}
