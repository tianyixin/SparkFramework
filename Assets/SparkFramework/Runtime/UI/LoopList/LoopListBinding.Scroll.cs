using System.Threading;
using Cysharp.Threading.Tasks;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace Spark.Runtime.UI
{
    internal sealed partial class LoopListBinding<TItem>
    {
        private static readonly Vector3[] Corners = new Vector3[4];

        private Tween scrollTween;
        private UniTaskCompletionSource scrollTcs;

        void ILoopListBinding.JumpTo(int index, ELoopListAlign align, float offset)
        {
            JumpTo(index, align, offset);
        }

        UniTask ILoopListBinding.ScrollToAsync(int index, ELoopListAlign align, float duration, Ease ease, float offset, CancellationToken cancellationToken)
        {
            Flush();
            return StartScrollAsync(ToItemIndex(index), align, duration, ease, offset, cancellationToken);
        }

        void ILoopListBinding.StopScroll()
        {
            StopScroll();
        }

        private async UniTask StartScrollAsync(int itemIndex, ELoopListAlign align, float duration, Ease ease, float offset, CancellationToken cancellationToken)
        {
            StopScroll();
            if (duration <= 0f)
            {
                FillTo(itemIndex, align, offset);
                return;
            }

            var distance = GetTargetPosition(itemIndex, align, offset) - GetCurrentPosition();
            var moved = 0f;
            var tcs = new UniTaskCompletionSource();
            scrollTcs = tcs;
            scrollTween = Tween.Custom(0f, distance, duration, value =>
                {
                    rect.ScrollBy(value - moved);
                    moved = value;
                }, ease, useUnscaledTime: true)
                .OnComplete(() =>
                {
                    scrollTween = default;
                    scrollTcs = null;
                    followScrolling = false;
                    Correct(itemIndex, align, offset, true);
                    tcs.TrySetResult();
                });

            var registration = cancellationToken.Register(() =>
            {
                if (scrollTcs == tcs)
                    StopScroll();
            });
            await using (registration)
            {
                await tcs.Task;
            }
        }

        private void StopScroll()
        {
            if (scrollTween.isAlive == false)
                return;

            var source = scrollTcs;
            scrollTween.Stop();
            scrollTween = default;
            scrollTcs = null;
            followScrolling = false;
            source.TrySetCanceled();
        }

        private void JumpTo(int index, ELoopListAlign align, float offset)
        {
            Flush();
            StopScroll();
            FillTo(ToItemIndex(index), align, offset);
        }

        private void FillTo(int itemIndex, ELoopListAlign align, float offset)
        {
            var line = itemIndex / rect.ConstraintCount;
            rect.RefillCells(line * rect.ConstraintCount, GetTargetPosition(itemIndex, align, offset) - GetLineStart(line) + rect.PaddingStart);
            Correct(itemIndex, align, offset, false);
        }

        private float GetTargetPosition(int itemIndex, ELoopListAlign align, float offset)
        {
            var line = itemIndex / rect.ConstraintCount;
            var lineStart = GetLineStart(line);
            var lineSize = GetLineSize(line);
            var viewSize = GetViewSize();
            var contentSize = GetContentSize();
            var position = align switch
            {
                ELoopListAlign.Start => IsFirstLine(line) ? 0f : lineStart,
                ELoopListAlign.Center => lineStart + (lineSize - viewSize) * 0.5f,
                _ => IsLastLine(line) ? contentSize - viewSize : lineStart + lineSize - viewSize,
            };

            position += offset;
            if (rect.Unrestricted || infinite)
                return position;

            var maxPosition = contentSize - viewSize;
            return rect.Reverse ? Mathf.Clamp(position, Mathf.Min(0f, maxPosition), maxPosition) : Mathf.Clamp(position, 0f, Mathf.Max(0f, maxPosition));
        }

        private float GetCurrentPosition()
        {
            if (rect.ItemEnd <= rect.ItemStart)
                return 0f;

            var firstItem = GetFirstItem(out var offset);
            return GetLineStart(firstItem / rect.ConstraintCount) + offset;
        }

        private int GetFirstItem(out float offset)
        {
            GetViewEdges(out var viewStart, out _);
            GetEdges(rect.Content, out var contentStart, out _);
            offset = viewStart - contentStart - rect.PaddingStart;

            var step = rect.ConstraintCount;
            var child = 0;
            while (rect.ItemStart + child + step < rect.ItemEnd)
            {
                var size = GetCellAtChild(child).Size;
                if (offset < size)
                    break;

                offset -= size + rect.Spacing;
                child += step;
            }

            return rect.ItemStart + child;
        }

        private float GetLineStart(int line)
        {
            if (infinite == false)
                return rect.PaddingStart + sizes.GetLineOffset(line) + rect.Spacing * line;

            var dataLine = ToDataIndex(line);
            var cycle = (line - dataLine) / itemCount;
            return rect.PaddingStart + cycle * GetCycleSize() + sizes.GetLineOffset(dataLine) + rect.Spacing * dataLine;
        }

        private float GetLineSize(int line)
        {
            if (infinite)
                line = ToDataIndex(line);

            return sizes.GetLineOffset(line + 1) - sizes.GetLineOffset(line);
        }

        private bool IsFirstLine(int line)
        {
            return infinite == false && line == 0;
        }

        private bool IsLastLine(int line)
        {
            return infinite == false && line == sizes.LineCount - 1;
        }

        private float GetContentSize()
        {
            var lineCount = sizes.LineCount;
            var padding = rect.PaddingStart + rect.PaddingEnd;
            return lineCount == 0 ? padding : padding + sizes.GetLineOffset(lineCount) + rect.Spacing * (lineCount - 1);
        }

        private float GetViewSize()
        {
            var viewRect = rect.ViewRect.rect;
            return rect.IsVertical ? viewRect.height : viewRect.width;
        }

        private void Correct(int itemIndex, ELoopListAlign align, float offset, bool allowJump)
        {
            if (TryGetCellAt(itemIndex, out var cell) == false)
            {
                if (allowJump)
                    FillTo(itemIndex, align, offset);
                return;
            }

            var content = rect.Content;
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);

            GetViewEdges(out var viewStart, out var viewEnd);
            GetEdges((RectTransform)cell.transform, out var itemStart, out var itemEnd);

            var line = itemIndex / rect.ConstraintCount;
            var delta = align switch
            {
                ELoopListAlign.Start => (IsFirstLine(line) ? itemStart - rect.PaddingStart : itemStart) - viewStart,
                ELoopListAlign.Center => (itemStart + itemEnd - viewStart - viewEnd) * 0.5f,
                _ => (IsLastLine(line) ? itemEnd + rect.PaddingEnd : itemEnd) - viewEnd,
            };

            delta += offset;
            if (rect.Unrestricted == false && infinite == false)
            {
                var minDelta = float.MinValue;
                var maxDelta = float.MaxValue;
                if (rect.ItemEnd >= Source.Count)
                {
                    GetEdges((RectTransform)content.GetChild(content.childCount - 1), out _, out var lastEnd);
                    maxDelta = lastEnd + rect.PaddingEnd - viewEnd;
                }

                if (rect.ItemStart == 0)
                {
                    GetEdges((RectTransform)content.GetChild(0), out var firstStart, out _);
                    minDelta = firstStart - rect.PaddingStart - viewStart;
                }

                delta = rect.Reverse ? Mathf.Min(Mathf.Max(delta, minDelta), maxDelta) : Mathf.Max(Mathf.Min(delta, maxDelta), minDelta);
            }

            rect.ScrollBy(delta);
        }

        private void GetViewEdges(out float start, out float end)
        {
            var viewRect = rect.ViewRect.rect;
            start = rect.IsVertical ? -viewRect.yMax : viewRect.xMin;
            end = rect.IsVertical ? -viewRect.yMin : viewRect.xMax;
        }

        private void GetEdges(RectTransform target, out float start, out float end)
        {
            target.GetWorldCorners(Corners);
            var viewRect = rect.ViewRect;
            var min = viewRect.InverseTransformPoint(Corners[0]);
            var max = viewRect.InverseTransformPoint(Corners[2]);
            start = rect.IsVertical ? -max.y : min.x;
            end = rect.IsVertical ? -min.y : max.x;
        }
    }
}