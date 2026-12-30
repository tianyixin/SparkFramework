using System.Collections.Generic;
using UnityEngine;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 循环列表的 Cell 池，每个模板一个缓存栈，回收的 Cell 挂在隐藏节点下
    /// </summary>
    internal sealed class LoopListCellPool
    {
        private readonly IReadOnlyList<LoopListCell> templates;
        private readonly Stack<LoopListCell>[] caches;
        private readonly Transform root;

        public LoopListCellPool(IReadOnlyList<LoopListCell> templates, Transform parent)
        {
            this.templates = templates;
            caches = new Stack<LoopListCell>[templates.Count];
            for (var i = 0; i < caches.Length; i++)
            {
                caches[i] = new Stack<LoopListCell>();
            }

            var rootObject = new GameObject("CellPool", typeof(RectTransform));
            rootObject.SetActive(false);
            root = rootObject.transform;
            root.SetParent(parent, false);
        }

        public LoopListCell Rent(int templateIndex)
        {
            var cache = caches[templateIndex];
            if (cache.Count > 0)
                return cache.Pop();

            var cell = Object.Instantiate(templates[templateIndex], root);
            cell.TemplateIndex = templateIndex;
            return cell;
        }

        public void Return(LoopListCell cell)
        {
            cell.transform.SetParent(root, false);
            caches[cell.TemplateIndex].Push(cell);
        }
    }
}
