using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Threading;
using ObservableCollections;
using PrimeTween;
using R3;
using Spark.Runtime.Core;
using Spark.Runtime.Extensions;
using UnityEngine;
using UnityEngine.UI;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 循环列表与可观察集合之间的类型化绑定，负责合帧同步与 Cell 绑定
    /// </summary>
    internal sealed partial class LoopListBinding<TItem> : DisposableObject, ILoopListBinding, LoopScrollPrefabSource, LoopScrollMultiDataSource where TItem : class
    {
        private readonly LoopList owner;
        private readonly ILoopListRect rect;
        private readonly LoopListCellPool pool;
        private readonly LoopListSizeCache<TItem> sizes;
        private readonly Func<TItem, int, int> templateSelector;
        private readonly Subject<object> itemClick;
        private readonly ReactiveProperty<bool> isEmpty;
        private readonly HashSet<int> replacedIndices = new HashSet<int>();
        private bool isDirty;
        private bool isBindingCell;

        private bool hasAnchor;
        private bool anchorTracking;
        private int anchorIndex;
        private float anchorOffset;

        private IReadOnlyObservableList<TItem> Source { get; }

        internal LoopListBinding(LoopList owner, IReadOnlyObservableList<TItem> source, Func<TItem, int, int> templateSelector, Func<TItem, int, float> sizeProvider)
        {
            this.owner = owner;
            this.templateSelector = templateSelector;
            rect = owner.rect;
            pool = owner.pool;
            infinite = owner.infinite;
            followNewest = owner.followNewest && infinite == false;
            followDuration = owner.followDuration;
            itemClick = owner.itemClick;
            isEmpty = owner.isEmpty;
            unreadCount = owner.unreadCount;
            Source = source;
            sizes = new LoopListSizeCache<TItem>(source, owner.sizeMode, rect, owner.templates.Count, SelectTemplate, sizeProvider);

            rect.SetSource(this, this, sizes);
            source.CollectionChanged += OnCollectionChanged;
            Refill();
        }

        public bool TryGetCell(int index, out LoopListCell<TItem> cell)
        {
            Flush();
            return infinite ? TryGetNearestCell(index, out cell) : TryGetCellAt(index, out cell);
        }

        public List<LoopListCell<TItem>> GetCells(List<LoopListCell<TItem>> results = null)
        {
            Flush();
            if (results != null)
                results.Clear();
            else
                results = new List<LoopListCell<TItem>>(rect.Content.childCount);

            var content = rect.Content;
            for (var i = 0; i < content.childCount; i++)
            {
                results.Add(content.GetChild(i).GetComponent<LoopListCell<TItem>>());
            }

            return results;
        }

        void ILoopListBinding.Flush()
        {
            Flush();
        }

        bool ILoopListBinding.RefillIfDirty()
        {
            if (isDirty == false)
                return false;

            Refill();
            return true;
        }

        void ILoopListBinding.OnCellClicked(LoopListCell cell)
        {
            itemClick.OnNext(((LoopListCell<TItem>)cell).Item);
        }

        void ILoopListBinding.OnCellSizeChanged(LoopListCell cell)
        {
            if (isBindingCell || sizes.IsFixed)
                return;

            sizes.Remove(((LoopListCell<TItem>)cell).Item);
            CaptureAnchor();
            isDirty = true;
            replacedIndices.Clear();
        }

        GameObject LoopScrollPrefabSource.GetObject(int index)
        {
            index = ToDataIndex(index);
            var cell = pool.Rent(SelectTemplate(Source[index], index));
            cell.Binding = this;
            return cell.gameObject;
        }

        void LoopScrollPrefabSource.ReturnObject(Transform trans)
        {
            var cell = trans.GetComponent<LoopListCell>();
            cell.Unbind();
            cell.Binding = null;
            pool.Return(cell);
        }

        void LoopScrollMultiDataSource.ProvideData(Transform transform, int index)
        {
            BindCell(transform.GetComponent<LoopListCell<TItem>>(), ToDataIndex(index));
        }

        protected override void OnDispose()
        {
            Source.CollectionChanged -= OnCollectionChanged;
            StopScroll();
            if (owner.IsDestroying == false)
                rect.ClearCells();

            rect.SetSource(null, null, null);
        }

        private void OnCollectionChanged(in NotifyCollectionChangedEventArgs<TItem> e)
        {
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Replace:
                    OnReplace(e);
                    return;
                case NotifyCollectionChangedAction.Add:
                    CaptureAnchor();
                    OnAdd(e.NewStartingIndex, e.IsSingleItem ? 1 : e.NewItems.Length);
                    sizes.MarkDirty();
                    break;
                case NotifyCollectionChangedAction.Remove:
                    CaptureAnchor();
                    OnRemove(e.OldStartingIndex, e.IsSingleItem ? 1 : e.OldItems.Length);
                    RemoveSizes(e.IsSingleItem, e.OldItem, e.OldItems);
                    break;
                case NotifyCollectionChangedAction.Move:
                    CaptureAnchor();
                    OnMove(e.OldStartingIndex, e.NewStartingIndex);
                    sizes.MarkDirty();
                    break;
                default:
                    CaptureAnchor();
                    anchorTracking = false;
                    sizes.Prune();
                    break;
            }

            isDirty = true;
            replacedIndices.Clear();
            SyncTotalCount();
            SyncUnread(e);

            isEmpty.Value = Source.Count == 0;
        }

        private void OnReplace(in NotifyCollectionChangedEventArgs<TItem> e)
        {
            RemoveSizes(e.IsSingleItem, e.OldItem, e.OldItems);
            if (isDirty)
                return;

            if (e.IsSingleItem)
            {
                replacedIndices.Add(e.NewStartingIndex);
                return;
            }

            for (var i = 0; i < e.NewItems.Length; i++)
            {
                replacedIndices.Add(e.NewStartingIndex + i);
            }
        }

        private void OnAdd(int startIndex, int count)
        {
            if (anchorTracking && startIndex <= anchorIndex)
                anchorIndex += count;
        }

        private void OnRemove(int startIndex, int count)
        {
            if (anchorTracking == false)
                return;

            if (startIndex + count <= anchorIndex)
            {
                anchorIndex -= count;
            }
            else if (startIndex <= anchorIndex)
            {
                anchorIndex = startIndex;
                anchorOffset = Mathf.Min(anchorOffset, 0f);
            }
        }

        private void OnMove(int oldIndex, int newIndex)
        {
            if (anchorTracking == false)
                return;

            if (oldIndex == anchorIndex)
                anchorIndex = newIndex;
            else if (oldIndex < anchorIndex && newIndex >= anchorIndex)
                anchorIndex--;
            else if (oldIndex > anchorIndex && newIndex <= anchorIndex)
                anchorIndex++;
        }

        private void RemoveSizes(bool isSingleItem, TItem oldItem, ReadOnlySpan<TItem> oldItems)
        {
            if (isSingleItem)
            {
                sizes.Remove(oldItem);
                return;
            }

            foreach (var item in oldItems)
            {
                sizes.Remove(item);
            }
        }

        private void Flush()
        {
            if (isDirty == false && replacedIndices.Count > 0)
            {
                CaptureAnchor();
                var content = rect.Content;
                for (var i = 0; i < content.childCount; i++)
                {
                    var cell = GetCellAtChild(i);
                    if (replacedIndices.Contains(cell.Index) && cell.TemplateIndex != SelectTemplate(Source[cell.Index], cell.Index))
                    {
                        isDirty = true;
                        break;
                    }
                }

                if (isDirty == false)
                {
                    for (var i = 0; i < content.childCount; i++)
                    {
                        var cell = GetCellAtChild(i);
                        if (replacedIndices.Contains(cell.Index) == false)
                            continue;

                        var oldSize = cell.Size;
                        BindCell(cell, cell.Index);
                        if (Mathf.Approximately(oldSize, cell.Size) == false)
                            isDirty = true;
                    }

                    replacedIndices.Clear();
                }
            }

            if (isDirty)
                Refill();
            else
                hasAnchor = false;

            if (unreadCount.Value > 0 && IsAtNewest())
                unreadCount.Value = 0;
        }

        private void Refill()
        {
            CaptureAnchor();
            var count = Source.Count;
            var follow = atNewest && anchorIndex >= 0 && count > 0;
            var animate = followDuration > 0f && (newestAdded || followScrolling);
            StopScroll();

            isDirty = false;
            hasAnchor = false;
            newestAdded = false;
            replacedIndices.Clear();
            SyncTotalCount();

            if (anchorIndex < 0 || count == 0)
                rect.RefillCells(rect.Reverse ? count : 0, 0f);
            else if (follow == false || animate)
                RestoreAnchor(Mathf.Min(anchorIndex, count - 1));

            if (follow)
                FollowNewestAsync(animate ? followDuration : 0f, Ease.OutCubic, CancellationToken.None).SafeForget();
            return;

            void RestoreAnchor(int index)
            {
                FillTo(index, ELoopListAlign.Start, IsFirstLine(index / rect.ConstraintCount) ? anchorOffset + rect.PaddingStart : anchorOffset);
            }
        }

        private void CaptureAnchor()
        {
            if (hasAnchor)
                return;

            hasAnchor = true;
            anchorTracking = rect.ItemEnd > rect.ItemStart;
            anchorOffset = 0f;
            anchorIndex = anchorTracking ? ToDataIndex(GetFirstItem(out anchorOffset)) : -1;
            atNewest = followNewest && (followScrolling || IsAtNewest());
        }

        private void BindCell(LoopListCell<TItem> cell, int index)
        {
            var item = Source[index];
            isBindingCell = true;
            cell.Bind(item, index);
            isBindingCell = false;
            cell.Size = sizes.Apply(cell, item, index);

            if (infinite && cell.Size + rect.Spacing <= 0f)
                throw new InvalidOperationException("[Spark.UI]无限循环的 Cell 尺寸与间距之和必须大于 0");
        }

        private bool TryGetCellAt(int itemIndex, out LoopListCell<TItem> cell)
        {
            if (itemIndex < rect.ItemStart || itemIndex >= rect.ItemEnd)
            {
                cell = null;
                return false;
            }

            cell = GetCellAtChild(itemIndex - rect.ItemStart);
            return true;
        }

        private bool TryGetNearestCell(int index, out LoopListCell<TItem> cell)
        {
            cell = null;
            var content = rect.Content;
            GetViewEdges(out var viewStart, out var viewEnd);
            var viewCenter = (viewStart + viewEnd) * 0.5f;
            var nearest = float.MaxValue;
            for (var i = 0; i < content.childCount; i++)
            {
                var candidate = GetCellAtChild(i);
                if (candidate.Index != index)
                    continue;

                GetEdges((RectTransform)candidate.transform, out var start, out var end);
                var distance = Mathf.Abs((start + end) * 0.5f - viewCenter);
                if (distance < nearest)
                {
                    nearest = distance;
                    cell = candidate;
                }
            }

            return cell != null;
        }

        private LoopListCell<TItem> GetCellAtChild(int childIndex)
        {
            return rect.Content.GetChild(childIndex).GetComponent<LoopListCell<TItem>>();
        }

        private int SelectTemplate(TItem item, int index)
        {
            return templateSelector?.Invoke(item, index) ?? 0;
        }
    }
}