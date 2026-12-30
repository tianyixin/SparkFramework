using System.Collections.Generic;
using UnityEngine;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// UI 根节点，按层级放置界面并维护显示顺序
    /// </summary>
    public sealed class UIRoot : MonoBehaviour
    {
        [SerializeField] private List<Canvas> layers;

        internal void InsertView(UIView view)
        {
            view.transform.SetParent(layers[(int)view.Layer].transform, false);
        }

        internal void OrderViews(IReadOnlyList<UIViewEntry> entries)
        {
            var hasLayer = false;
            var siblingIndex = 0;
            var currentLayer = default(EUILayer);
            for (var i = 0; i < entries.Count; i++)
            {
                var view = entries[i].View;
                if (view == null)
                    continue;
                if (hasLayer == false || view.Layer != currentLayer)
                {
                    hasLayer = true;
                    siblingIndex = 0;
                    currentLayer = view.Layer;
                }

                view.transform.SetSiblingIndex(siblingIndex++);
            }
        }
    }
}
