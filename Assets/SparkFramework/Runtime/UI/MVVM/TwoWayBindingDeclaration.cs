using System;
using Spark.Runtime.Core;
using R3;

namespace Spark.Runtime.UI.MVVM
{
    /// <summary>
    /// 双向绑定声明，数据与目标互相写入
    /// </summary>
    internal sealed class TwoWayBindingDeclaration<TViewModel, T> : IBindingDeclaration<TViewModel> where TViewModel : class
    {
        private readonly Func<TViewModel, ReactiveProperty<T>> selector;
        private readonly IPropertyBindingTarget<T> target;

        internal TwoWayBindingDeclaration(Func<TViewModel, ReactiveProperty<T>> selector, IPropertyBindingTarget<T> target)
        {
            this.selector = selector;
            this.target = target;
        }

        public void Connect(TViewModel viewModel, IDisposableBag connections)
        {
            var source = selector.Invoke(viewModel);
            connections.Add(source.Subscribe(target, static (value, state) => state.Write(value)));
            connections.Add(target.Changes.Subscribe(source, static (value, state) => state.Value = value));
        }

        public void ResetTarget() => target.Reset();
    }
}
