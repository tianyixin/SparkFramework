using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using ObservableCollections;
using PrimeTween;
using R3;
using UnityEngine;
using UnityEngine.UI;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 基于 LoopScrollRect 的循环列表，绑定可观察集合并复用 Cell
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LoopList : MonoBehaviour
    {
        [Tooltip("Cell 模板，不能放在 Content 下")] [SerializeField] internal List<LoopListCell> templates = new List<LoopListCell>();

        [Tooltip("Cell 尺寸来源，网格固定使用 cellSize")] [SerializeField] internal ELoopListSizeMode sizeMode = ELoopListSizeMode.Fixed;

        [Tooltip("跟随最新数据：停在最新端时新数据自动露出，否则保持位置并累计未读；reverseDirection 开启时最新端为末项，否则为 0 号项")] [SerializeField] internal bool followNewest;

        [Tooltip("跟随新数据的滚动时长，0 为瞬时")] [SerializeField] [Min(0f)] internal float followDuration = 0.2f;

        [Tooltip("无限循环：首尾相接，只支持单列，开启后跟随最新无效")] [SerializeField] internal bool infinite;

        internal ILoopListRect rect;
        internal LoopListCellPool pool;
        private ILoopListBinding binding;

        internal readonly Subject<object> itemClick = new Subject<object>();
        internal readonly ReactiveProperty<bool> isEmpty = new ReactiveProperty<bool>(true);
        internal readonly ReactiveProperty<int> unreadCount = new ReactiveProperty<int>();

        internal bool IsDestroying { get; private set; }

        /// <summary>
        /// 数据源是否为空，未绑定时为 true；跨绑定持续有效
        /// </summary>
        public ReadOnlyReactiveProperty<bool> IsEmpty => isEmpty;

        /// <summary>
        /// 未停在最新端时在最新端新增的数据数量，回到最新端、换绑或解绑时清零；仅在开启跟随最新时统计
        /// </summary>
        public ReadOnlyReactiveProperty<int> UnreadCount => unreadCount;

        /// <summary>
        /// 绑定数据源，已有绑定时先释放；templateSelector 按数据返回模板序号，为空时使用 0 号模板；Provided 模式必须传入 sizeProvider
        /// </summary>
        public void Bind<TItem>(IReadOnlyObservableList<TItem> source, Func<TItem, int, int> templateSelector = null, Func<TItem, int, float> sizeProvider = null) where TItem : class
        {
            rect ??= GetComponent<ILoopListRect>();
            if (rect.Content.TryGetComponent<GridLayoutGroup>(out var grid))
            {
                if (infinite)
                    throw new InvalidOperationException("[Spark.UI]无限循环不支持网格布局");

                var startAxis = rect.IsVertical ? GridLayoutGroup.Axis.Horizontal : GridLayoutGroup.Axis.Vertical;
                if (grid.startAxis != startAxis)
                    throw new InvalidOperationException($"[Spark.UI]{(rect.IsVertical ? "纵向" : "横向")}网格的 Start Axis 必须为 {startAxis}");
            }
            else if (sizeMode == ELoopListSizeMode.Provided && sizeProvider == null)
                throw new ArgumentNullException(nameof(sizeProvider), "[Spark.UI]Provided 尺寸模式必须传入 sizeProvider");

            binding?.Dispose();
            binding = null;
            pool ??= new LoopListCellPool(templates, transform);
            binding = new LoopListBinding<TItem>(this, source, templateSelector, sizeProvider);

            isEmpty.Value = source.Count == 0;
            unreadCount.Value = 0;
        }

        /// <summary>
        /// 释放当前绑定并回收全部 Cell
        /// </summary>
        public void Unbind()
        {
            if (binding == null)
                return;

            binding.Dispose();
            binding = null;
            isEmpty.Value = true;
            unreadCount.Value = 0;
        }

        /// <summary>
        /// Cell 调用 NotifyClicked 时发出对应数据，TItem 需与绑定的数据类型一致；跨绑定持续有效
        /// </summary>
        public Observable<TItem> OnItemClicked<TItem>() where TItem : class
        {
            return itemClick.Cast<object, TItem>();
        }

        /// <summary>
        /// 获取指定索引已创建的 Cell，会先应用待处理的数据变更；无限循环时同一数据有多个 Cell，返回离视口中心最近的
        /// </summary>
        public bool TryGetCell<TItem>(int index, out LoopListCell<TItem> cell) where TItem : class
        {
            return ((LoopListBinding<TItem>)binding).TryGetCell(index, out cell);
        }

        /// <summary>
        /// 获取当前已创建的全部 Cell（含视口外的缓冲 Cell），会先应用待处理的数据变更
        /// </summary>
        public List<LoopListCell<TItem>> GetCells<TItem>(List<LoopListCell<TItem>> results = null) where TItem : class
        {
            return ((LoopListBinding<TItem>)binding).GetCells(results);
        }

        /// <summary>
        /// 立即跳转到指定项，会先应用待处理的数据变更；offset 为额外偏移，正值朝末端；无限循环时就近跳转
        /// </summary>
        public void JumpTo(int index, ELoopListAlign align, float offset = 0f)
        {
            binding.JumpTo(index, align, offset);
        }

        /// <summary>
        /// 带动画滚动到指定项，会先应用待处理的数据变更；拖拽、新的跳转、数据结构变化、禁用或销毁时以取消结束
        /// </summary>
        public UniTask ScrollToAsync(int index, ELoopListAlign align, float duration = 0.3f, Ease ease = Ease.OutCubic, float offset = 0f, CancellationToken cancellationToken = default)
        {
            return binding.ScrollToAsync(index, align, duration, ease, offset, cancellationToken);
        }

        /// <summary>
        /// 停止进行中的滚动动画
        /// </summary>
        public void StopScroll()
        {
            binding?.StopScroll();
        }

        /// <summary>
        /// 滚动到最新端，会先应用待处理的数据变更；滚动期间到达的新数据会继续跟随
        /// </summary>
        public UniTask ScrollToNewestAsync(float duration, Ease ease = Ease.OutCubic, CancellationToken cancellationToken = default)
        {
            return binding.ScrollToNewestAsync(duration, ease, cancellationToken);
        }

        internal void OnRectInterrupt()
        {
            binding?.StopScroll();
        }

        internal void SyncBinding()
        {
            binding?.Flush();
        }

        internal bool RefillPending()
        {
            return binding != null && binding.RefillIfDirty();
        }

        private void OnDisable()
        {
            binding?.StopScroll();
        }

        private void OnDestroy()
        {
            IsDestroying = true;
            binding?.Dispose();
            itemClick.Dispose();
            isEmpty.Dispose();
            unreadCount.Dispose();
        }
    }
}
