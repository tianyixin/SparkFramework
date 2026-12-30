using System;
using Spark.Runtime.Core;
using R3;

namespace Spark.Runtime.UI.MVVM
{
    /// <summary>
    /// 回写绑定声明，订阅目标变化并写回数据
    /// </summary>
    internal sealed class OneWayToSourceBindingDeclaration<TViewModel, T> : IBindingDeclaration<TViewModel> where TViewModel : class
    {
        private readonly Func<TViewModel, ReactiveProperty<T>> selector;
        private readonly IChangeBindingTarget<T> target;

        internal OneWayToSourceBindingDeclaration(Func<TViewModel, ReactiveProperty<T>> selector, IChangeBindingTarget<T> target)
        {
            this.selector = selector;
            this.target = target;
        }

        public void Connect(TViewModel viewModel, IDisposableBag connections)
        {
            var source = selector.Invoke(viewModel);
            connections.Add(target.Changes.Subscribe(source, static (value, state) => state.Value = value));
        }

        public void ResetTarget() => target.Reset();
    }
}
