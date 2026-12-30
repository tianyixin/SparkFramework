using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Spark.Runtime.Asset;
using Spark.Runtime.Core;
using Spark.Runtime.Logger;
using Spark.Runtime.UI.MVVM;
using UnityEngine;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 界面和 Widget 的基类，管理直接子 Widget
    /// </summary>
    public abstract class UIElement : MonoBehaviour
    {
        private IAssetModule assetModule;
        private BindingScope bindingScope;

        // TODO: 是否需要保存 Widget 来源?
        private readonly List<UIWidget> widgets = new List<UIWidget>();
        private CancellationTokenSource cancellationSource;

        /// <summary>
        /// 是否处于显示状态
        /// </summary>
        public bool IsVisible { get; internal set; }

        /// <summary>
        /// 显示期间有效，隐藏或关闭时取消
        /// </summary>
        protected CancellationToken CancellationToken { get; private set; } = new CancellationToken(true);

        /// <summary>
        /// 直接管理的子 Widget
        /// </summary>
        public IReadOnlyList<UIWidget> Widgets => widgets;

        protected virtual void Awake()
        {
            assetModule = Framework.Get<IAssetModule>();
            OnInit();
        }

        protected virtual void OnDestroy()
        {
            DisposeBindingScope();
            CancelToken();
            OnDispose();
        }

        /// <summary>
        /// Awake 时调用
        /// </summary>
        protected abstract void OnInit();

        /// <summary>
        /// 销毁时调用
        /// </summary>
        protected abstract void OnDispose();

        /// <summary>
        /// 每次拿到数据时调用，负责把数据显示到界面上
        /// </summary>
        protected virtual void OnRefresh(object data) { }

        /// <summary>
        /// 按地址创建 Widget 并纳入管理，父节点须位于本节点之下
        /// </summary>
        public async UniTask<T> CreateWidgetAsync<T>(string location, Transform parent = null) where T : UIWidget
        {
            parent ??= transform;
            if (parent.IsChildOf(transform) == false)
                throw new ArgumentException("[Spark.UI]Widget 父级必须是宿主 Transform 的子级", nameof(parent));

            var cancellationToken = CancellationToken;
            var instance = await assetModule.InstantiateAsync(location, parent, cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                assetModule.ReleaseInstance(instance);
                throw new OperationCanceledException("[Spark.UI]创建 Widget 已取消");
            }

            return AttachWidget(instance.GetComponent<T>());
        }

        /// <summary>
        /// 按预制体创建 Widget 并纳入管理，父节点须位于本节点之下
        /// </summary>
        public T CreateWidget<T>(T prefab, Transform parent = null) where T : UIWidget
        {
            parent ??= transform;
            if (parent.IsChildOf(transform) == false)
                throw new ArgumentException("[Spark.UI]Widget 父级必须是宿主 Transform 的子级", nameof(parent));

            var widget = Instantiate(prefab, parent);
            return AttachWidget(widget);
        }

        /// <summary>
        /// 将已有的 Widget 纳入管理
        /// </summary>
        public void AddWidget<T>(T widget) where T : UIWidget
        {
            AttachWidget(widget);
        }

        /// <summary>
        /// 将 Widget 移出管理，不销毁
        /// </summary>
        public void RemoveWidget(UIWidget widget)
        {
            Detach(widget);
        }

        /// <summary>
        /// 隐藏并销毁 Widget
        /// </summary>
        public void DestroyWidget(UIWidget widget)
        {
            if (widget.IsVisible)
                widget.Hide();

            Detach(widget);
            widget.DestroyWidgets();
            assetModule.ReleaseInstance(widget.gameObject);
        }

        internal BindingScope<TViewModel> CreateBindingScope<TViewModel>() where TViewModel : class
        {
            if (bindingScope != null)
                throw new InvalidOperationException("[Spark.UI]UI 已创建托管 BindingScope，不能重复创建");

            bindingScope = new BindingScope<TViewModel>();
            return bindingScope as BindingScope<TViewModel>;
        }

        internal void ClearBindingContext()
        {
            if (bindingScope != null && bindingScope.IsDisposed == false)
                bindingScope.ClearDataContext();
        }

        internal void DisposeBindingScope()
        {
            if (bindingScope != null && bindingScope.IsDisposed == false)
                bindingScope.Dispose();
        }

        internal void HideWidgets()
        {
            for (var i = 0; i < widgets.Count; i++)
            {
                if (widgets[i].IsVisible)
                    widgets[i].Hide();
            }
        }

        internal void DestroyWidgets()
        {
            while (widgets.Count > 0)
            {
                DestroyWidget(widgets[widgets.Count - 1]);
            }
        }

        internal void CreateToken()
        {
            cancellationSource = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            CancellationToken = cancellationSource.Token;
        }

        internal void CancelToken()
        {
            if (cancellationSource == null)
                return;
            var source = cancellationSource;
            cancellationSource = null;
            try
            {
                source.Cancel();
            }
            finally
            {
                source.Dispose();
            }
        }

        private T AttachWidget<T>(T widget) where T : UIWidget
        {
            if (widget.transform != transform && widget.transform.IsChildOf(transform) == false)
                throw new ArgumentException("[Spark.UI]Widget 必须位于宿主 Transform 子树内", nameof(widget));
            if (widget.Parent != null)
            {
                Log.Error("[Spark.UI]Widget 已被其他宿主管理");
                return widget;
            }

            widget.Parent = this;
            widgets.Add(widget);
            return widget;
        }

        private void Detach(UIWidget widget)
        {
            if (widget.Parent != this)
                throw new InvalidOperationException("[Spark.UI]Widget 不属于当前直接宿主");

            widget.Parent = null;
            widgets.Remove(widget);
        }
    }
}