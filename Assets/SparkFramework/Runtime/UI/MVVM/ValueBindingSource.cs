using System;

namespace Spark.Runtime.UI.MVVM
{
    /// <summary>
    /// 普通值绑定源，只支持一次性绑定
    /// </summary>
    public readonly struct ValueBindingSource<TViewModel, T> where TViewModel : class
    {
        private readonly BindingScope<TViewModel> scope;
        private readonly Func<TViewModel, T> selector;

        internal ValueBindingSource(BindingScope<TViewModel> scope, Func<TViewModel, T> selector)
        {
            this.scope = scope;
            this.selector = selector;
        }

        /// <summary>
        /// 指定绑定目标
        /// </summary>
        public Binding Bind(IWriteBindingTarget<T> target) => new Binding(scope, selector, target);

        /// <summary>
        /// 普通值绑定
        /// </summary>
        public readonly struct Binding
        {
            private readonly BindingScope<TViewModel> scope;
            private readonly Func<TViewModel, T> selector;
            private readonly IWriteBindingTarget<T> target;

            internal Binding(BindingScope<TViewModel> scope, Func<TViewModel, T> selector, IWriteBindingTarget<T> target)
            {
                this.scope = scope;
                this.selector = selector;
                this.target = target;
            }

            /// <summary>
            /// 每次连接时写入一次
            /// </summary>
            public void OneTime() => scope.Register(new OneTimeBindingDeclaration<TViewModel, T>(selector, target));
        }
    }
}
