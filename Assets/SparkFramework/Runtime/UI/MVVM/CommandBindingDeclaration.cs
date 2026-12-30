using System;
using Spark.Runtime.Core;
using R3;

namespace Spark.Runtime.UI.MVVM
{
    /// <summary>
    /// 命令绑定声明，订阅事件并在命令可执行时执行
    /// </summary>
    internal sealed class CommandBindingDeclaration<TViewModel, T, TEvent> : IBindingDeclaration<TViewModel> where TViewModel : class
    {
        private readonly Func<TViewModel, ReactiveCommand<T>> selector;
        private readonly IBindingEvent<TEvent> target;
        private readonly Func<TViewModel, TEvent, T> parameter;

        internal CommandBindingDeclaration(Func<TViewModel, ReactiveCommand<T>> selector, IBindingEvent<TEvent> target, Func<TViewModel, TEvent, T> parameter)
        {
            this.selector = selector;
            this.target = target;
            this.parameter = parameter;
        }

        public void Connect(TViewModel viewModel, IDisposableBag connections)
        {
            var command = selector.Invoke(viewModel);
            connections.Add(target.Events.Subscribe((command, viewModel, parameter), static (value, state) =>
            {
                if (state.command.CanExecute())
                    state.command.Execute(state.parameter.Invoke(state.viewModel, value));
            }));
        }

        public void ResetTarget() { }
    }
}
