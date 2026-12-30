using System.Collections.Specialized;
using System.Threading;
using Cysharp.Threading.Tasks;
using ObservableCollections;
using PrimeTween;
using R3;
using UnityEngine;

namespace Spark.Runtime.UI
{
    internal sealed partial class LoopListBinding<TItem>
    {
        private const float NewestTolerance = 1f;

        private readonly bool followNewest;
        private readonly float followDuration;
        private readonly ReactiveProperty<int> unreadCount;

        private bool atNewest;
        private bool newestAdded;
        private bool followScrolling;

        private int NewestIndex => rect.Reverse ? Source.Count - 1 : 0;

        private ELoopListAlign NewestAlign => rect.Reverse ? ELoopListAlign.End : ELoopListAlign.Start;

        public UniTask ScrollToNewestAsync(float duration, Ease ease = Ease.OutCubic, CancellationToken cancellationToken = default)
        {
            Flush();
            return Source.Count == 0 ? UniTask.CompletedTask : FollowNewestAsync(duration, ease, cancellationToken);
        }

        private UniTask FollowNewestAsync(float duration, Ease ease, CancellationToken cancellationToken)
        {
            var task = StartScrollAsync(ToItemIndex(NewestIndex), NewestAlign, duration, ease, 0f, cancellationToken);
            followScrolling = scrollTween.isAlive;
            return task;
        }

        private void SyncUnread(in NotifyCollectionChangedEventArgs<TItem> e)
        {
            if (followNewest == false)
                return;

            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:
                {
                    var count = e.IsSingleItem ? 1 : e.NewItems.Length;
                    var isNewest = rect.Reverse ? e.NewStartingIndex + count == Source.Count : e.NewStartingIndex == 0;
                    if (isNewest == false)
                        return;

                    if (atNewest)
                        newestAdded = true;
                    else
                        unreadCount.Value += count;
                    return;
                }
                case NotifyCollectionChangedAction.Remove:
                {
                    var count = e.IsSingleItem ? 1 : e.OldItems.Length;
                    var unreadStart = rect.Reverse ? Source.Count + count - unreadCount.Value : 0;
                    var overlap = Mathf.Min(e.OldStartingIndex + count, unreadStart + unreadCount.Value) - Mathf.Max(e.OldStartingIndex, unreadStart);
                    if (overlap > 0)
                        unreadCount.Value -= overlap;
                    return;
                }
                case NotifyCollectionChangedAction.Reset:
                    unreadCount.Value = 0;
                    return;
            }
        }

        private bool IsAtNewest()
        {
            if (rect.ItemEnd <= rect.ItemStart)
                return true;

            var content = rect.Content;
            GetViewEdges(out var viewStart, out var viewEnd);
            if (rect.Reverse)
            {
                if (rect.ItemEnd < rect.TotalCount)
                    return false;

                GetEdges((RectTransform)content.GetChild(content.childCount - 1), out _, out var lastEnd);
                return lastEnd + rect.PaddingEnd <= viewEnd + NewestTolerance;
            }

            if (rect.ItemStart > 0)
                return false;

            GetEdges((RectTransform)content.GetChild(0), out var firstStart, out _);
            return firstStart - rect.PaddingStart >= viewStart - NewestTolerance;
        }
    }
}
