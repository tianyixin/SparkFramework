using Spark.Runtime.UI.MVVM;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 由界面或其他 Widget 管理的局部 UI
    /// </summary>
    public abstract class UIWidget : UIElement
    {
        internal UIElement Parent;

        protected override void OnDestroy()
        {
            DisposeBindingScope();
            Hide();
            if (Parent != null)
                Parent.RemoveWidget(this);
            base.OnDestroy();
        }

        /// <summary>
        /// 显示并刷新数据，已显示时只刷新数据
        /// </summary>
        public void Show(object data = null)
        {
            if (IsVisible)
            {
                OnRefresh(data);
                return;
            }

            IsVisible = true;
            CreateToken();
            OnShow(data);
            OnRefresh(data);
        }

        /// <summary>
        /// 隐藏，同时隐藏子 Widget
        /// </summary>
        public void Hide()
        {
            if (IsVisible == false)
                return;

            IsVisible = false;
            CancelToken();
            HideWidgets();
            ClearBindingContext();
            OnHide();
        }

        /// <summary>
        /// 显示时调用
        /// </summary>
        protected abstract void OnShow(object data);

        /// <summary>
        /// 隐藏时调用
        /// </summary>
        protected abstract void OnHide();
    }

    /// <summary>
    /// 带数据绑定的 Widget
    /// </summary>
    public abstract class UIWidget<TViewModel> : UIWidget where TViewModel : class
    {
        protected BindingScope<TViewModel> Bindings { get; private set; }

        protected override void Awake()
        {
            Bindings = CreateBindingScope<TViewModel>();
            base.Awake();
        }
    }
}