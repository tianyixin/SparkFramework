using System;
using Spark.Runtime.Core;

namespace Spark.Runtime.UI.MVVM
{
    /// <summary>
    /// 一次性绑定声明，连接时取值写入目标
    /// </summary>
    internal sealed class OneTimeBindingDeclaration<TViewModel, T> : IBindingDeclaration<TViewModel> where TViewModel : class
    {
        private readonly Func<TViewModel, T> selector;
        private readonly IWriteBindingTarget<T> target;

        internal OneTimeBindingDeclaration(Func<TViewModel, T> selector, IWriteBindingTarget<T> target)
        {
            this.selector = selector;
            this.target = target;
        }

        public void Connect(TViewModel viewModel, IDisposableBag connections)
        {
            target.Write(selector.Invoke(viewModel));
        }

        public void ResetTarget() => target.Reset();
    }
}
