using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// LoopList 使用的横向滚动组件，Content 挂 GridLayoutGroup 时为网格
    /// </summary>
    [AddComponentMenu("Spark/UI/Loop List Horizontal Rect")]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LoopList))]
    public sealed class LoopListHorizontalRect : LoopHorizontalScrollRectMulti, ILoopListRect
    {
        private LoopList owner;

        private LoopList Owner => owner ??= GetComponent<LoopList>();

        RectTransform ILoopListRect.Content => m_Content;

        RectTransform ILoopListRect.ViewRect => viewRect;

        bool ILoopListRect.IsVertical => false;

        int ILoopListRect.ConstraintCount => contentConstraintCount;

        float ILoopListRect.Spacing => contentSpacing;

        float ILoopListRect.PaddingStart
        {
            get
            {
                _ = contentSpacing;
                return m_ContentLeftPadding;
            }
        }

        float ILoopListRect.PaddingEnd
        {
            get
            {
                _ = contentSpacing;
                return m_ContentRightPadding;
            }
        }

        bool ILoopListRect.Unrestricted => movementType == MovementType.Unrestricted;

        bool ILoopListRect.Reverse => reverseDirection;

        int ILoopListRect.TotalCount
        {
            get => totalCount;
            set => totalCount = value;
        }

        int ILoopListRect.ItemStart => itemTypeStart;

        int ILoopListRect.ItemEnd => itemTypeEnd;

        void ILoopListRect.SetSource(LoopScrollPrefabSource prefabSource, LoopScrollMultiDataSource dataSource, LoopScrollSizeHelper sizeHelper)
        {
            this.prefabSource = prefabSource;
            this.dataSource = dataSource;
            this.sizeHelper = sizeHelper;
        }

        void ILoopListRect.RefillCells(int startItem, float contentOffset)
        {
            var dragDelta = m_Content.anchoredPosition - m_ContentStartPosition;
            RefillCells(reverseDirection ? totalCount - startItem : startItem, contentOffset);
            m_ContentStartPosition = m_Content.anchoredPosition - dragDelta;
        }

        void ILoopListRect.ScrollBy(float delta)
        {
            StopMovement();
            var offset = GetVector(delta);
            m_ContentStartPosition += offset;
            SetContentAnchoredPosition(m_Content.anchoredPosition + offset);
        }

        public override void OnBeginDrag(PointerEventData eventData)
        {
            Owner.OnRectInterrupt();
            base.OnBeginDrag(eventData);
        }

        public override void OnScroll(PointerEventData data)
        {
            Owner.OnRectInterrupt();
            base.OnScroll(data);
        }

        protected override void LateUpdate()
        {
            Owner.SyncBinding();
            base.LateUpdate();
        }

        protected override bool UpdateItems(ref Bounds viewBounds, ref Bounds contentBounds)
        {
            return Owner.RefillPending() || base.UpdateItems(ref viewBounds, ref contentBounds);
        }
    }
}
