using System;
using R3;

namespace Spark.Runtime.UI.MVVM
{
    /// <summary>
    /// 数据流绑定源，支持单向绑定和订阅
    /// </summary>
    public readonly struct ObservableBindingSource<TViewModel, T> where TViewModel : class
    {
        private readonly BindingScope<TViewModel> scope;
        private readonly Func<TViewModel, Observable<T>> selector;

        internal ObservableBindingSource(BindingScope<TViewModel> scope, Func<TViewModel, Observable<T>> selector)
        {
            this.scope = scope;
            this.selector = selector;
        }

        /// <summary>
        /// 指定绑定目标
        /// </summary>
        public Binding Bind(IWriteBindingTarget<T> target) => new Binding(scope, selector, target);

        /// <summary>
        /// 订阅数据流，随数据上下文连接和断开
        /// </summary>
        public void Subscribe(Action<T> onNext)
        {
            Bind(BindingTarget.Create(onNext, null)).OneWay();
        }

        /// <summary>
        /// 数据流绑定
        /// </summary>
        public readonly struct Binding
        {
            private readonly BindingScope<TViewModel> scope;
            private readonly Func<TViewModel, Observable<T>> selector;
            private readonly IWriteBindingTarget<T> target;

            internal Binding(BindingScope<TViewModel> scope, Func<TViewModel, Observable<T>> selector, IWriteBindingTarget<T> target)
            {
                this.scope = scope;
                this.selector = selector;
                this.target = target;
            }

            /// <summary>
            /// 数据变化时写入目标
            /// </summary>
            public void OneWay() => scope.Register(new OneWayBindingDeclaration<TViewModel, T>(selector, target));
        }
    }
}
