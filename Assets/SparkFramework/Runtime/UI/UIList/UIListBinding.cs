using System.Collections.Generic;
using System.Collections.Specialized;
using ObservableCollections;
using R3;
using Spark.Runtime.Core;
using UnityEngine;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 简易列表与可观察集合之间的类型化绑定，按集合事件增量同步 Cell
    /// </summary>
    internal sealed class UIListBinding<TItem> : DisposableObject, IUIListBinding where TItem : class
    {
        private readonly UIList owner;
        private readonly RectTransform content;
        private readonly List<UIListCell<TItem>> cells = new List<UIListCell<TItem>>();
        private readonly Subject<object> itemClick;
        private readonly ReactiveProperty<bool> isEmpty;

        private IReadOnlyObservableList<TItem> Source { get; }

        internal IReadOnlyList<UIListCell<TItem>> Cells => cells;

        internal UIListBinding(UIList owner, IReadOnlyObservableList<TItem> source)
        {
            this.owner = owner;
            content = owner.Content;
            itemClick = owner.itemClick;
            isEmpty = owner.isEmpty;
            Source = source;

            for (var i = 0; i < source.Count; i++)
            {
                AddCell(i);
            }

            source.CollectionChanged += OnCollectionChanged;
        }

        void IUIListBinding.OnCellClicked(UIListCell cell)
        {
            itemClick.OnNext(((UIListCell<TItem>)cell).Item);
        }

        protected override void OnDispose()
        {
            Source.CollectionChanged -= OnCollectionChanged;

            if (owner.IsDestroying == false)
            {
                foreach (var cell in cells)
                {
                    ReleaseCell(cell);
                }
            }

            cells.Clear();
        }

        private void OnCollectionChanged(in NotifyCollectionChangedEventArgs<TItem> e)
        {
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    OnAdd(e.NewStartingIndex, e.IsSingleItem ? 1 : e.NewItems.Length);
                    break;
                case NotifyCollectionChangedAction.Remove:
                    OnRemove(e.OldStartingIndex, e.IsSingleItem ? 1 : e.OldItems.Length);
                    break;
                case NotifyCollectionChangedAction.Replace:
                    OnReplace(e.NewStartingIndex, e.IsSingleItem ? 1 : e.NewItems.Length);
                    break;
                case NotifyCollectionChangedAction.Move:
                    OnMove(e.OldStartingIndex, e.NewStartingIndex);
                    break;
                default:
                    OnReset();
                    break;
            }

            isEmpty.Value = Source.Count == 0;
        }

        private void OnAdd(int startIndex, int count)
        {
            for (var i = startIndex; i < startIndex + count; i++)
            {
                AddCell(i);
            }

            UpdateIndices(startIndex + count, cells.Count);
        }

        private void OnRemove(int startIndex, int count)
        {
            for (var i = startIndex; i < startIndex + count; i++)
            {
                ReleaseCell(cells[i]);
            }

            cells.RemoveRange(startIndex, count);
            UpdateIndices(startIndex, cells.Count);
        }

        private void OnReplace(int startIndex, int count)
        {
            for (var i = startIndex; i < startIndex + count; i++)
            {
                cells[i].Bind(Source[i], i);
            }
        }

        private void OnMove(int oldIndex, int newIndex)
        {
            var cell = cells[oldIndex];
            cells.RemoveAt(oldIndex);
            cells.Insert(newIndex, cell);
            cell.transform.SetSiblingIndex(newIndex);
            UpdateIndices(Mathf.Min(oldIndex, newIndex), Mathf.Max(oldIndex, newIndex) + 1);
        }

        private void OnReset()
        {
            var count = Source.Count;
            var sharedCount = Mathf.Min(cells.Count, count);
            for (var i = 0; i < sharedCount; i++)
            {
                cells[i].Bind(Source[i], i);
            }

            if (cells.Count > count)
            {
                for (var i = count; i < cells.Count; i++)
                {
                    ReleaseCell(cells[i]);
                }

                cells.RemoveRange(count, cells.Count - count);
                return;
            }

            for (var i = cells.Count; i < count; i++)
            {
                AddCell(i);
            }
        }

        private void AddCell(int index)
        {
            var cell = (UIListCell<TItem>)owner.Rent();
            cell.Binding = this;
            var cellTransform = cell.transform;
            cellTransform.SetParent(content, false);
            cellTransform.SetSiblingIndex(index);
            cells.Insert(index, cell);
            cell.Bind(Source[index], index);
        }

        private void ReleaseCell(UIListCell<TItem> cell)
        {
            cell.Unbind();
            cell.Binding = null;
            owner.Return(cell);
        }

        private void UpdateIndices(int start, int end)
        {
            for (var i = start; i < end; i++)
            {
                cells[i].SetIndex(i);
            }
        }
    }
}
