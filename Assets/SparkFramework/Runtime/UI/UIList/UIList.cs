using System.Collections.Generic;
using ObservableCollections;
using R3;
using UnityEngine;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 基于原生布局的简易列表，绑定可观察集合，每条数据对应一个 Cell
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UIList : MonoBehaviour
    {
        [Tooltip("Cell 的父节点，布局由其上的 LayoutGroup 决定；为空时使用自身")] [SerializeField] private RectTransform content;

        [Tooltip("Cell 模板，可以是预制体或场景中隐藏的节点")] [SerializeField] private UIListCell template;

        private readonly Stack<UIListCell> pool = new Stack<UIListCell>();
        private Transform poolRoot;
        private IUIListBinding binding;

        internal readonly Subject<object> itemClick = new Subject<object>();
        internal readonly ReactiveProperty<bool> isEmpty = new ReactiveProperty<bool>(true);

        internal bool IsDestroying { get; private set; }

        internal RectTransform Content => content != null ? content : (RectTransform)transform;

        /// <summary>
        /// 数据源是否为空，未绑定时为 true；跨绑定持续有效
        /// </summary>
        public ReadOnlyReactiveProperty<bool> IsEmpty => isEmpty;

        /// <summary>
        /// 绑定数据源，已有绑定时先释放
        /// </summary>
        public void Bind<TItem>(IReadOnlyObservableList<TItem> source) where TItem : class
        {
            binding?.Dispose();
            binding = new UIListBinding<TItem>(this, source);

            isEmpty.Value = source.Count == 0;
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
        }

        /// <summary>
        /// Cell 调用 NotifyClicked 时发出对应数据，TItem 需与绑定的数据类型一致；跨绑定持续有效
        /// </summary>
        public Observable<TItem> OnItemClicked<TItem>() where TItem : class
        {
            return itemClick.Cast<object, TItem>();
        }

        /// <summary>
        /// 获取指定索引的 Cell
        /// </summary>
        public UIListCell<TItem> GetCell<TItem>(int index) where TItem : class
        {
            return ((UIListBinding<TItem>)binding).Cells[index];
        }

        /// <summary>
        /// 与数据源一一对应的全部 Cell，返回内部列表，数据变化后随之变化
        /// </summary>
        public IReadOnlyList<UIListCell<TItem>> GetCells<TItem>() where TItem : class
        {
            return ((UIListBinding<TItem>)binding).Cells;
        }

        internal UIListCell Rent()
        {
            if (pool.Count > 0)
                return pool.Pop();

            if (poolRoot == null)
            {
                var rootObject = new GameObject("CellPool", typeof(RectTransform));
                rootObject.SetActive(false);
                poolRoot = rootObject.transform;
                poolRoot.SetParent(transform, false);
            }

            var cell = Instantiate(template, poolRoot);
            if (cell.gameObject.activeSelf == false)
                cell.gameObject.SetActive(true);

            return cell;
        }

        internal void Return(UIListCell cell)
        {
            cell.transform.SetParent(poolRoot, false);
            pool.Push(cell);
        }

        private void OnDestroy()
        {
            IsDestroying = true;
            binding?.Dispose();
            itemClick.Dispose();
            isEmpty.Dispose();
        }
    }
}
