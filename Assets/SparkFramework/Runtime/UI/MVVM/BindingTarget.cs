using System;
using R3;

namespace Spark.Runtime.UI.MVVM
{
    /// <summary>
    /// 创建自定义绑定目标
    /// </summary>
    public static class BindingTarget
    {
        /// <summary>
        /// 创建可写入的目标
        /// </summary>
        public static IWriteBindingTarget<T> Create<T>(Action<T> write, Action reset) => new WriteTarget<T>(write, reset);

        /// <summary>
        /// 创建可监听变化的目标
        /// </summary>
        public static IChangeBindingTarget<T> Create<T>(Observable<T> changes, Action reset) => new ChangeTarget<T>(changes, reset);

        /// <summary>
        /// 创建可写入且可监听变化的目标
        /// </summary>
        public static IPropertyBindingTarget<T> Create<T>(Action<T> write, Observable<T> changes, Action reset) => new PropertyTarget<T>(write, changes, reset);

        /// <summary>
        /// 创建绑定事件
        /// </summary>
        public static IBindingEvent<T> Event<T>(Observable<T> events) => new EventTarget<T>(events);

        /// <summary>
        /// 转换目标的值类型，用于双向绑定
        /// </summary>
        public static IPropertyBindingTarget<TSource> Convert<TTarget, TSource>(this IPropertyBindingTarget<TTarget> target, Func<TSource, TTarget> toTarget, Func<TTarget, TSource> toSource)
        {
            return Create<TSource>(value => target.Write(toTarget.Invoke(value)), target.Changes.Select(toSource), target.Reset);
        }

        internal static IWriteBindingTarget<T> Create<T, TState>(TState state, Action<T, TState> write, bool reset) => new WriteTarget<T, TState>(state, write, reset);

        internal static IPropertyBindingTarget<T> Create<T, TState>(TState state, Action<T, TState> write, Observable<T> changes, bool reset) => new PropertyTarget<T, TState>(state, write, changes, reset);

        /// <summary>
        /// 带状态的可写入目标，重置时写入默认值
        /// </summary>
        private class WriteTarget<T, TState> : IWriteBindingTarget<T>
        {
            private readonly TState state;
            private readonly Action<T, TState> write;
            private readonly bool reset;

            public WriteTarget(TState state, Action<T, TState> write, bool reset)
            {
                this.state = state;
                this.write = write;
                this.reset = reset;
            }

            public void Write(T value) => write.Invoke(value, state);

            public void Reset()
            {
                if (reset)
                    Write(default);
            }
        }

        /// <summary>
        /// 带状态的可写入且可监听变化的目标
        /// </summary>
        private sealed class PropertyTarget<T, TState> : WriteTarget<T, TState>, IPropertyBindingTarget<T>
        {
            public Observable<T> Changes { get; }

            public PropertyTarget(TState state, Action<T, TState> write, Observable<T> changes, bool reset) : base(state, write, reset)
            {
                Changes = changes;
            }
        }

        /// <summary>
        /// 可写入的目标
        /// </summary>
        private class WriteTarget<T> : IWriteBindingTarget<T>
        {
            private readonly Action<T> write;
            private readonly Action reset;

            public WriteTarget(Action<T> write, Action reset)
            {
                this.write = write;
                this.reset = reset;
            }

            public void Write(T value) => write.Invoke(value);
            public void Reset() => reset?.Invoke();
        }

        /// <summary>
        /// 可监听变化的目标
        /// </summary>
        private sealed class ChangeTarget<T> : IChangeBindingTarget<T>
        {
            private readonly Action reset;

            public Observable<T> Changes { get; }

            public ChangeTarget(Observable<T> changes, Action reset)
            {
                Changes = changes;
                this.reset = reset;
            }

            public void Reset() => reset?.Invoke();
        }

        /// <summary>
        /// 可写入且可监听变化的目标
        /// </summary>
        private sealed class PropertyTarget<T> : WriteTarget<T>, IPropertyBindingTarget<T>
        {
            public Observable<T> Changes { get; }

            public PropertyTarget(Action<T> write, Observable<T> changes, Action reset) : base(write, reset)
            {
                Changes = changes;
            }
        }

        /// <summary>
        /// 绑定事件
        /// </summary>
        private sealed class EventTarget<T> : IBindingEvent<T>
        {
            public Observable<T> Events { get; }

            public EventTarget(Observable<T> events)
            {
                Events = events;
            }
        }
    }
}
