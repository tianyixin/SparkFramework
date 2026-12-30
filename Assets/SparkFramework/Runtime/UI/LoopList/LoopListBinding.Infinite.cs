using UnityEngine;

namespace Spark.Runtime.UI
{
    internal sealed partial class LoopListBinding<TItem>
    {
        private readonly bool infinite;

        private int itemCount;

        private void SyncTotalCount()
        {
            itemCount = Source.Count;
            rect.TotalCount = infinite && itemCount > 0 ? -1 : itemCount;
        }

        private int ToDataIndex(int itemIndex)
        {
            return infinite ? (itemIndex % itemCount + itemCount) % itemCount : itemIndex;
        }

        private int ToItemIndex(int index)
        {
            if (infinite == false || rect.ItemEnd <= rect.ItemStart)
                return index;

            var firstItem = GetFirstItem(out _);
            var delta = ToDataIndex(index - firstItem);
            if (delta > itemCount / 2)
                delta -= itemCount;

            return firstItem + delta;
        }

        private float GetCycleSize()
        {
            return sizes.GetLineOffset(itemCount) + rect.Spacing * itemCount;
        }
    }
}
