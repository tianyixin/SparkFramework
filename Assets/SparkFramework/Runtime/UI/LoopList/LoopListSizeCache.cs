using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 循环列表的尺寸缓存，按数据引用记录尺寸，并为插件提供按行累计的尺寸
    /// </summary>
    internal sealed class LoopListSizeCache<TItem> : LoopScrollSizeHelper where TItem : class
    {
        private readonly IReadOnlyList<TItem> source;
        private readonly ELoopListSizeMode mode;
        private readonly bool vertical;
        private readonly int constraintCount = 1;
        private readonly float gridCellSize = -1f;

        private readonly Func<TItem, int, float> sizeProvider;
        private readonly Func<TItem, int, int> templateSelector;

        private readonly float[] templateSizes;
        private readonly List<float> lineOffsets = new List<float>();
        private readonly Dictionary<TItem, float> itemSizes = new Dictionary<TItem, float>(ReferenceComparer.Instance);

        private float measuredSum;
        private int measuredCount;
        private bool linesDirty = true;

        public LoopListSizeCache(IReadOnlyList<TItem> source, ELoopListSizeMode mode, ILoopListRect rect, int templateCount, Func<TItem, int, int> templateSelector, Func<TItem, int, float> sizeProvider)
        {
            this.source = source;
            this.mode = mode;
            this.templateSelector = templateSelector;
            this.sizeProvider = sizeProvider;
            vertical = rect.IsVertical;
            templateSizes = new float[templateCount];
            Array.Fill(templateSizes, -1f);

            if (rect.Content.TryGetComponent<GridLayoutGroup>(out var grid))
            {
                constraintCount = grid.constraintCount;
                gridCellSize = vertical ? grid.cellSize.y : grid.cellSize.x;
            }
        }

        private bool IsGrid => gridCellSize >= 0f;

        public bool IsFixed => IsGrid || mode == ELoopListSizeMode.Fixed;

        private float Estimate => measuredCount > 0 ? measuredSum / measuredCount : 0f;

        public float GetItemSize(int index)
        {
            if (IsGrid)
                return gridCellSize;

            var item = source[index];
            switch (mode)
            {
                case ELoopListSizeMode.Provided:
                    return sizeProvider.Invoke(item, index);
                case ELoopListSizeMode.Fixed:
                    var templateSize = templateSizes[templateSelector.Invoke(item, index)];
                    return templateSize >= 0f ? templateSize : Estimate;
                default:
                    return itemSizes.TryGetValue(item, out var size) ? size : Estimate;
            }
        }

        public float Apply(LoopListCell cell, TItem item, int index)
        {
            if (IsGrid)
                return gridCellSize;

            var cellRect = (RectTransform)cell.transform;
            switch (mode)
            {
                case ELoopListSizeMode.Provided:
                {
                    var size = sizeProvider.Invoke(item, index);
                    cell.ApplySize(size, vertical);
                    return size;
                }
                case ELoopListSizeMode.Fixed:
                {
                    var templateIndex = cell.TemplateIndex;
                    if (templateSizes[templateIndex] < 0f)
                    {
                        var size = Measure(cellRect);
                        templateSizes[templateIndex] = size;
                        measuredSum += size;
                        measuredCount++;
                        linesDirty = true;
                    }

                    return templateSizes[templateIndex];
                }
                default:
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(cellRect);
                    var size = Measure(cellRect);
                    if (itemSizes.TryGetValue(item, out var oldSize))
                    {
                        if (Mathf.Approximately(oldSize, size))
                            return size;

                        measuredSum += size - oldSize;
                        itemSizes[item] = size;
                    }
                    else
                    {
                        itemSizes.Add(item, size);
                        measuredSum += size;
                        measuredCount++;
                    }

                    linesDirty = true;
                    return size;
                }
            }

            float Measure(RectTransform cellRect)
            {
                return vertical ? LoopScrollSizeUtils.GetPreferredHeight(cellRect) : LoopScrollSizeUtils.GetPreferredWidth(cellRect);
            }
        }

        public void Remove(TItem item)
        {
            if (itemSizes.Remove(item, out var size))
            {
                measuredSum -= size;
                measuredCount--;
            }

            linesDirty = true;
        }

        public void Prune()
        {
            linesDirty = true;
            if (itemSizes.Count == 0)
                return;

            var survived = new Dictionary<TItem, float>(ReferenceComparer.Instance);
            for (var i = 0; i < source.Count; i++)
            {
                var item = source[i];
                if (itemSizes.TryGetValue(item, out var size))
                    survived.TryAdd(item, size);
            }

            itemSizes.Clear();
            measuredSum = 0f;
            foreach (var pair in survived)
            {
                itemSizes.Add(pair.Key, pair.Value);
                measuredSum += pair.Value;
            }

            measuredCount = itemSizes.Count;
        }

        public int LineCount
        {
            get
            {
                EnsureLines();
                return lineOffsets.Count - 1;
            }
        }

        public float GetLineOffset(int line)
        {
            EnsureLines();
            return lineOffsets[line];
        }

        public void MarkDirty()
        {
            linesDirty = true;
        }

        float LoopScrollSizeHelper.GetItemsSize(int lineStart, int lineEnd)
        {
            EnsureLines();

            var lastLine = lineOffsets.Count - 1;
            return lineOffsets[Mathf.Min(lineEnd, lastLine)] - lineOffsets[Mathf.Min(lineStart, lastLine)];
        }

        private void EnsureLines()
        {
            if (linesDirty == false)
                return;

            linesDirty = false;
            lineOffsets.Clear();
            lineOffsets.Add(0f);

            var lineCount = (source.Count + constraintCount - 1) / constraintCount;
            var sum = 0f;
            for (var line = 0; line < lineCount; line++)
            {
                sum += IsGrid ? gridCellSize : GetItemSize(line);
                lineOffsets.Add(sum);
            }
        }

        /// <summary>
        /// 按引用比较数据项，避免业务重写 Equals 后不同对象共用尺寸
        /// </summary>
        private sealed class ReferenceComparer : IEqualityComparer<TItem>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();

            public bool Equals(TItem x, TItem y)
            {
                return ReferenceEquals(x, y);
            }

            public int GetHashCode(TItem obj)
            {
                return RuntimeHelpers.GetHashCode(obj);
            }
        }
    }
}
