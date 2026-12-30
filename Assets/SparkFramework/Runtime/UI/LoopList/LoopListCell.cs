using System.Threading;
using Spark.Runtime.Extensions;
using Spark.Runtime.UI.MVVM;
using UnityEngine;
using UnityEngine.UI;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 循环列表 Cell 的非泛型基类，负责与列表和对象池的连接
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public abstract class LoopListCell : MonoBehaviour
    {
        internal float Size;
        internal int TemplateIndex;
        internal ILoopListBinding Binding;

        private LayoutElement layoutElement;

        /// <summary>
        /// 当前绑定的数据索引，未绑定时为 -1
        /// </summary>
        public int Index { get; private protected set; } = -1;

        /// <summary>
        /// 通知列表本 Cell 被点击，由业务按钮调用
        /// </summary>
        protected void NotifyClicked()
        {
            Binding.OnCellClicked(this);
        }

        /// <summary>
        /// 通知列表本 Cell 内容变化导致尺寸改变，下一同步点重新测量并保持滚动位置；未绑定、绑定过程中、Fixed 模式或网格下调用无效
        /// </summary>
        protected void NotifySizeChanged()
        {
            if (Index >= 0)
                Binding.OnCellSizeChanged(this);
        }

        internal abstract void Unbind();

        internal void ApplySize(float size, bool vertical)
        {
            layoutElement ??= this.GetOrAddComponent<LayoutElement>();
            var axis = vertical ? RectTransform.Axis.Vertical : RectTransform.Axis.Horizontal;
            if (vertical)
                layoutElement.preferredHeight = size;
            else
                layoutElement.preferredWidth = size;

            ((RectTransform)transform).SetSizeWithCurrentAnchors(axis, size);
        }
    }

    /// <summary>
    /// 循环列表 Cell 基类，按数据类型提供绑定作用域与绑定生命周期
    /// </summary>
    public abstract class LoopListCell<TItem> : LoopListCell where TItem : class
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
