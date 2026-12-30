using System;
using System.Collections.Generic;
using R3;
using Spark.Runtime.Logger;
using DisposableBag = Spark.Runtime.Core.DisposableBag;

namespace Spark.Runtime.UI.MVVM
{
    /// <summary>
    /// 绑定作用域，管理一组绑定与数据上下文的连接
    /// </summary>
    public sealed class BindingScope<TViewModel> : BindingScope where TViewModel : class
    {
        private TViewModel dataContext;
        private DisposableBag connections;
        private readonly List<IBindingDeclaration<TViewModel>> declarations = new List<IBindingDeclaration<TViewModel>>();

        /// <summary>
        /// 数据上下文，设置后重新连接全部绑定，设为 null 时重置目标
        /// </summary>
        public TViewModel DataContext
        {
            get => dataContext;
            set
            {
                if (IsDisposed)
                {
                    Log.Error("[Spark.UI]绑定作用域已释放");
                    return;
                }

                if (ReferenceEquals(dataContext, value))
                    return;

                connections?.Dispose();
                connections = null;
                dataContext = value;

                if (dataContext == null)
                {
                    foreach (var declaration in declarations)
                    {
                        declaration.ResetTarget();
                    }
                }
                else
                {
                    connections = new DisposableBag();
                    foreach (var declaration in declarations)
                    {
                        declaration.Connect(dataContext, connections);
                    }
                }
            }
        }

        /// <summary>
        /// 以普通值为绑定源
        /// </summary>
        public ValueBindingSource<TViewModel, T> Source<T>(Func<TViewModel, T> selector) => new ValueBindingSource<TViewModel, T>(this, selector);

        /// <summary>
        /// 以数据流为绑定源
        /// </summary>
        public ObservableBindingSource<TViewModel, T> Source<T>(Func<TViewModel, Observable<T>> selector) => new ObservableBindingSource<TViewModel, T>(this, selector);

        /// <summary>
        /// 以只读响应式属性为绑定源
        /// </summary>
        public ObservableBindingSource<TViewModel, T> Source<T>(Func<TViewModel, ReadOnlyReactiveProperty<T>> selector) => new ObservableBindingSource<TViewModel, T>(this, selector);

        /// <summary>
        /// 以响应式属性为绑定源
        /// </summary>
        public PropertyBindingSource<TViewModel, T> Source<T>(Func<TViewModel, ReactiveProperty<T>> selector) => new PropertyBindingSource<TViewModel, T>(this, selector);

        /// <summary>
        /// 以无参命令为绑定源
        /// </summary>
        public CommandBindingSource<TViewModel> Source(Func<TViewModel, ReactiveCommand> selector) => new CommandBindingSource<TViewModel>(this, selector);

        /// <summary>
        /// 以有参命令为绑定源
        /// </summary>
        public CommandBindingSource<TViewModel, T> Source<T>(Func<TViewModel, ReactiveCommand<T>> selector) => new CommandBindingSource<TViewModel, T>(this, selector);

        internal override void ClearDataContext()
        {
            DataContext = null;
        }

        internal void Register(IBindingDeclaration<TViewModel> declaration)
        {
            if (IsDisposed)
            {
                Log.Error("[Spark.UI]绑定作用域已释放");
                return;
            }

            declarations.Add(declaration);
            if (dataContext != null)
                declaration.Connect(dataContext, connections);
        }

        protected override void OnDispose()
        {
            connections?.Dispose();
            declarations.Clear();
            connections = null;
            dataContext = null;
        }
    }
}
