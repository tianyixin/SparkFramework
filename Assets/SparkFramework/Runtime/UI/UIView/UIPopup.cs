using Spark.Runtime.UI.MVVM;
using UnityEngine;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 弹窗，可显示背景遮罩
    /// </summary>
    public abstract class UIPopup : UIWindow
    {
        [SerializeField] private bool enableMask;
        internal bool EnableMask => enableMask;

        private PopupMask mask;
        internal PopupMask Mask => enableMask ? mask ??= GetComponent<PopupMask>() : null;
    }

    /// <summary>
    /// 带数据绑定的弹窗
    /// </summary>
    public abstract class UIPopup<TViewModel> : UIPopup where TViewModel : class
    {
        protected BindingScope<TViewModel> Bindings { get; private set; }

        protected override void Awake()
        {
            Bindings = CreateBindingScope<TViewModel>();
            base.Awake();
        }
    }
}
