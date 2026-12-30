using System;
using Spark.Runtime.Core;
using R3;

namespace Spark.Runtime.UI.MVVM
{
    /// <summary>
    /// 单向绑定声明，订阅数据流并写入目标
    /// </summary>
    internal sealed class OneWayBindingDeclaration<TViewModel, T> : IBindingDeclaration<TViewModel> where TViewModel : class
    {
        private readonly Func<TViewModel, Observable<T>> selector;
        private readonly IWriteBindingTarget<T> target;

        internal OneWayBindingDeclaration(Func<TViewModel, Observable<T>> selector, IWriteBindingTarget<T> target)
        {
            this.selector = selector;
            this.target = target;
        }

        public void Connect(TViewModel viewModel, IDisposableBag connections)
        {
            connections.Add(selector.Invoke(viewModel).Subscribe(target, static (value, state) => state.Write(value)));
        }

        public void ResetTarget() => target.Reset();
    }
}
