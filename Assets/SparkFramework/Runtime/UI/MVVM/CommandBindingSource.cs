using System;
using R3;

namespace Spark.Runtime.UI.MVVM
{
    /// <summary>
    /// 无参命令绑定源，任意事件都可触发
    /// </summary>
    public readonly struct CommandBindingSource<TViewModel> where TViewModel : class
    {
        private readonly BindingScope<TViewModel> scope;
        private readonly Func<TViewModel, ReactiveCommand> selector;

        internal CommandBindingSource(BindingScope<TViewModel> scope, Func<TViewModel, ReactiveCommand> selector)
        {
            this.scope = scope;
            this.selector = selector;
        }

        /// <summary>
        /// 指定触发事件
        /// </summary>
        public Binding<TEvent> Bind<TEvent>(IBindingEvent<TEvent> target) => new Binding<TEvent>(scope, selector, target);

        /// <summary>
        /// 无参命令绑定
        /// </summary>
        public readonly struct Binding<TEvent>
        {
            private readonly CommandBindingSource<TViewModel, Unit>.ParameterBinding<TEvent> binding;

            internal Binding(BindingScope<TViewModel> scope, Func<TViewModel, ReactiveCommand> selector, IBindingEvent<TEvent> target)
            {
                binding = new CommandBindingSource<TViewModel, Unit>.ParameterBinding<TEvent>(scope, selector, target);
            }

            /// <summary>
            /// 事件触发且命令可执行时执行命令
            /// </summary>
            public void Command() => binding.Command(static () => Unit.Default);

            /// <summary>
            /// 事件触发且命令可执行时执行命令
            /// </summary>
            public void Command(Func<Unit> parameter) => binding.Command(parameter);

            /// <summary>
            /// 事件触发且命令可执行时执行命令
            /// </summary>
            public void Command(Func<TViewModel, Unit> parameter) => binding.Command(parameter);
        }
    }

    /// <summary>
    /// 有参命令绑定源，事件值或函数结果作为命令参数
    /// </summary>
    public readonly struct CommandBindingSource<TViewModel, T> where TViewModel : class
    {
        private readonly BindingScope<TViewModel> scope;
        private readonly Func<TViewModel, ReactiveCommand<T>> selector;

        internal CommandBindingSource(BindingScope<TViewModel> scope, Func<TViewModel, ReactiveCommand<T>> selector)
        {
            this.scope = scope;
            this.selector = selector;
        }

        /// <summary>
        /// 指定触发事件，事件值直接作为命令参数
        /// </summary>
        public Binding Bind(IBindingEvent<T> target) => new Binding(scope, selector, target);

        /// <summary>
        /// 指定触发事件，命令参数由函数提供
        /// </summary>
        public ParameterBinding<TEvent> Bind<TEvent>(IBindingEvent<TEvent> target) => new ParameterBinding<TEvent>(scope, selector, target);

        /// <summary>
        /// 有参命令绑定
        /// </summary>
        public readonly struct Binding
        {
            private readonly BindingScope<TViewModel> scope;
            private readonly Func<TViewModel, ReactiveCommand<T>> selector;
            private readonly IBindingEvent<T> target;

            internal Binding(BindingScope<TViewModel> scope, Func<TViewModel, ReactiveCommand<T>> selector, IBindingEvent<T> target)
            {
                this.scope = scope;
                this.selector = selector;
                this.target = target;
            }

            /// <summary>
            /// 事件触发且命令可执行时以事件值为参数执行命令
            /// </summary>
            public void Command() => scope.Register(new CommandBindingDeclaration<TViewModel, T, T>(selector, target, static (_, value) => value));

            /// <summary>
            /// 事件触发且命令可执行时以函数结果为参数执行命令
            /// </summary>
            public void Command(Func<T> parameter) => new ParameterBinding<T>(scope, selector, target).Command(parameter);

            /// <summary>
            /// 事件触发且命令可执行时以函数结果为参数执行命令
            /// </summary>
            public void Command(Func<TViewModel, T> parameter) => new ParameterBinding<T>(scope, selector, target).Command(parameter);
        }

        /// <summary>
        /// 由函数提供参数的有参命令绑定
        /// </summary>
        public readonly struct ParameterBinding<TEvent>
        {
            private readonly BindingScope<TViewModel> scope;
            private readonly Func<TViewModel, ReactiveCommand<T>> selector;
            private readonly IBindingEvent<TEvent> target;

            internal ParameterBinding(BindingScope<TViewModel> scope, Func<TViewModel, ReactiveCommand<T>> selector, IBindingEvent<TEvent> target)
            {
                this.scope = scope;
                this.selector = selector;
                this.target = target;
            }

            /// <summary>
            /// 事件触发且命令可执行时以函数结果为参数执行命令
            /// </summary>
            public void Command(Func<T> parameter) => scope.Register(new CommandBindingDeclaration<TViewModel, T, TEvent>(selector, target, (_, _) => parameter.Invoke()));

            /// <summary>
            /// 事件触发且命令可执行时以函数结果为参数执行命令
            /// </summary>
            public void Command(Func<TViewModel, T> parameter) => scope.Register(new CommandBindingDeclaration<TViewModel, T, TEvent>(selector, target, (viewModel, _) => parameter.Invoke(viewModel)));
        }
    }
}
