using System.Threading;
using Spark.Runtime.UI.MVVM;
using UnityEngine;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 简易列表 Cell 的非泛型基类，负责与列表绑定的连接
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public abstract class UIListCell : MonoBehaviour
    {
        internal IUIListBinding Binding;

        /// <summary>
        /// 当前绑定的数据索引，未绑定时为 -1
        /// </summary>
        public int Index { get; private protected set; } = -1;

        /// <summary>
        /// 通知列表本项被点击，由业务按钮调用
        /// </summary>
        protected void NotifyClicked()
        {
            Binding.OnCellClicked(this);
        }

        internal void SetIndex(int index)
        {
            Index = index;
        }

        internal abstract void Unbind();
    }

    /// <summary>
    /// 简易列表 Cell 基类，按数据类型提供绑定作用域与绑定生命周期
    /// </summary>
    public abstract class UIListCell<TItem> : UIListCell where TItem : class
    {
        private CancellationTokenSource cancellationSource;

        /// <summary>
        /// 当前绑定的数据，未绑定时为 null
        /// </summary>
        public TItem Item { get; private set; }

        /// <summary>
        /// 数据绑定作用域，在 OnInit 中声明绑定，DataContext 由列表管理
        /// </summary>
        protected BindingScope<TItem> Bindings { get; private set; }

        /// <summary>
        /// 本次绑定期间有效，解绑或销毁时取消
        /// </summary>
        protected CancellationToken CancellationToken { get; private set; } = new CancellationToken(true);

        protected virtual void Awake()
        {
            Initialize();
        }

        protected virtual void OnDestroy()
        {
            Unbind();
            Bindings.Dispose();
            OnDispose();
        }

        internal void Bind(TItem item, int index)
        {
            Initialize();
            Unbind();

            Item = item;
            Index = index;
            cancellationSource = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            CancellationToken = cancellationSource.Token;
            Bindings.DataContext = item;
            OnBind(item, index);
        }

        internal override void Unbind()
        {
            if (Index < 0)
                return;

            OnUnbind();
            cancellationSource.Cancel();
            cancellationSource.Dispose();
            cancellationSource = null;
            CancellationToken = new CancellationToken(true);
            Bindings.DataContext = null;
            Item = null;
            Index = -1;
        }

        protected abstract void OnInit();

        protected virtual void OnDispose() { }

        protected virtual void OnBind(TItem item, int index) { }

        protected virtual void OnUnbind() { }

        private void Initialize()
        {
            if (Bindings != null)
                return;

            Bindings = new BindingScope<TItem>();
            OnInit();
        }
    }
}
