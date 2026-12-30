using Spark.Runtime.UI.MVVM;
using UnityEngine;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 窗口，参与顶层判定并支持打开关闭动画
    /// </summary>
    public abstract class UIWindow : UIView
    {
        [SerializeField] private bool enableSafeArea;
        [SerializeField] private bool enableAnimation;

        private UIAnimation uiAnimation;
        internal UIAnimation Animation => enableAnimation ? uiAnimation ??= GetComponent<UIAnimation>() : null;

        internal void Pause()
        {
            OnPause();
        }

        internal void Resume()
        {
            OnResume();
        }

        /// <summary>
        /// 失去顶层时调用
        /// </summary>
        protected virtual void OnPause()
        {
        }

        /// <summary>
        /// 重新成为顶层时调用
        /// </summary>
        protected virtual void OnResume()
        {
        }
    }

    /// <summary>
    /// 带数据绑定的窗口
    /// </summary>
    public abstract class UIWindow<TViewModel> : UIWindow where TViewModel : class
    {
        protected BindingScope<TViewModel> Bindings { get; private set; }

        protected override void Awake()
        {
            Bindings = CreateBindingScope<TViewModel>();
            base.Awake();
        }
    }
}