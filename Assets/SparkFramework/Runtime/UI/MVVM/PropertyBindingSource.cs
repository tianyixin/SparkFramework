using System;
using R3;

namespace Spark.Runtime.UI.MVVM
{
    /// <summary>
    /// 响应式属性绑定源，按目标能力支持单向、双向或回写
    /// </summary>
    public readonly struct PropertyBindingSource<TViewModel, T> where TViewModel : class
    {
        private readonly BindingScope<TViewModel> scope;
        private readonly Func<TViewModel, ReactiveProperty<T>> selector;

        internal PropertyBindingSource(BindingScope<TViewModel> scope, Func<TViewModel, ReactiveProperty<T>> selector)
        {
            this.scope = scope;
            this.selector = selector;
        }

        /// <summary>
        /// 指定可写入的目标
        /// </summary>
        public ObservableBindingSource<TViewModel, T>.Binding Bind(IWriteBindingTarget<T> target) => new ObservableBindingSource<TViewModel, T>.Binding(scope, selector, target);

        /// <summary>
        /// 指定可监听变化的目标
        /// </summary>
        public SourceBinding Bind(IChangeBindingTarget<T> target) => new SourceBinding(scope, selector, target);

        /// <summary>
        /// 指定可写入且可监听变化的目标
        /// </summary>
        public Binding Bind(IPropertyBindingTarget<T> target) => new Binding(scope, selector, target);

        /// <summary>
        /// 订阅数据变化，随数据上下文连接和断开
        /// </summary>
        public void Subscribe(Action<T> onNext)
        {
            Bind(BindingTarget.Create(onNext, null)).OneWay();
        }

        /// <summary>
        /// 响应式属性绑定
        /// </summary>
        public readonly struct Binding
        {
            private readonly BindingScope<TViewModel> scope;
            private readonly Func<TViewModel, ReactiveProperty<T>> selector;
            private readonly IPropertyBindingTarget<T> target;

            internal Binding(BindingScope<TViewModel> scope, Func<TViewModel, ReactiveProperty<T>> selector, IPropertyBindingTarget<T> target)
            {
                this.scope = scope;
                this.selector = selector;
                this.target = target;
            }

            /// <summary>
            /// 数据变化时写入目标
            /// </summary>
            public void OneWay() => scope.Register(new OneWayBindingDeclaration<TViewModel, T>(selector, target));

            /// <summary>
            /// 双向同步，连接时先用数据初始化目标
            /// </summary>
            public void TwoWay() => scope.Register(new TwoWayBindingDeclaration<TViewModel, T>(selector, target));

            /// <summary>
            /// 目标变化时写回数据
            /// </summary>
            public void OneWayToSource() => scope.Register(new OneWayToSourceBindingDeclaration<TViewModel, T>(selector, target));
        }

        /// <summary>
        /// 回写数据的响应式属性绑定
        /// </summary>
        public readonly struct SourceBinding
        {
            private readonly BindingScope<TViewModel> scope;
            private readonly Func<TViewModel, ReactiveProperty<T>> selector;
            private readonly IChangeBindingTarget<T> target;

            internal SourceBinding(BindingScope<TViewModel> scope, Func<TViewModel, ReactiveProperty<T>> selector, IChangeBindingTarget<T> target)
            {
                this.scope = scope;
                this.selector = selector;
                this.target = target;
            }

            /// <summary>
            /// 目标变化时写回数据
            /// </summary>
            public void OneWayToSource() => scope.Register(new OneWayToSourceBindingDeclaration<TViewModel, T>(selector, target));
        }
    }
}
