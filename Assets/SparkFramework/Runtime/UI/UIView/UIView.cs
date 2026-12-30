using Spark.Runtime.UI.MVVM;
using UnityEngine;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 由 UI 模块打开和关闭的界面
    /// </summary>
    public abstract class UIView : UIElement
    {
        [SerializeField] private EUILayer layer;
        [SerializeField, Range(-1000, 1000)] private int order;

        internal EUILayer Layer => layer;
        internal int Order => order;
        internal EUIViewState State { get; private set; } = EUIViewState.Closed;

        internal void BeginOpen(object data)
        {
            State = EUIViewState.Opening;
            IsVisible = true;
            CreateToken();
            OnOpen(data);
            OnRefresh(data);
        }

        internal void Refresh(object data)
        {
            OnRefresh(data);
        }

        internal void CompleteOpen()
        {
            State = EUIViewState.Opened;
            OnOpened();
        }

        internal void BeginClose()
        {
            State = EUIViewState.Closing;
            IsVisible = false;
            CancelToken();
            OnClose();
        }

        internal void CompleteClose()
        {
            State = EUIViewState.Closed;
            ClearBindingContext();
            HideWidgets();
            OnClosed();
        }

        /// <summary>
        /// 开始打开时调用
        /// </summary>
        protected virtual void OnOpen(object data)
        {
        }

        /// <summary>
        /// 打开完成后调用
        /// </summary>
        protected virtual void OnOpened()
        {
        }

        /// <summary>
        /// 开始关闭时调用
        /// </summary>
        protected virtual void OnClose()
        {
        }

        /// <summary>
        /// 关闭完成后调用
        /// </summary>
        protected virtual void OnClosed()
        {
        }
    }

    /// <summary>
    /// 带数据绑定的界面
    /// </summary>
    public abstract class UIView<TViewModel> : UIView where TViewModel : class
    {
        protected BindingScope<TViewModel> Bindings { get; private set; }

        protected override void Awake()
        {
            Bindings = CreateBindingScope<TViewModel>();
            base.Awake();
        }
    }
}