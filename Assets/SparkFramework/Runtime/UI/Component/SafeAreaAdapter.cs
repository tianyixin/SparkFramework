using System;
using Spark.Runtime.Logger;
using UnityEngine;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 将目标节点适配到屏幕安全区
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaAdapter : MonoBehaviour
    {
        /// <summary>
        /// 需要避让安全区的屏幕边缘
        /// </summary>
        [Flags]
        private enum ESafeEdges
        {
            None = 0,
            Left = 1,
            Right = 2,
            Top = 4,
            Bottom = 8,
            All = Left | Right | Top | Bottom,
        }

        [SerializeField] private RectTransform target;

        [Header("安全区适配范围")] [SerializeField] private ESafeEdges edges = ESafeEdges.All;

        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

#if UNITY_EDITOR || !UNITY_STANDALONE_WIN

        private void OnEnable()
        {
            if (target == null)
            {
                Log.Error("[Spark.UI]未设置安全区适配目标");
                enabled = false;
                return;
            }

            Refresh(true);
        }

        private void Update()
        {
            Refresh(false);
        }

        private void Refresh(bool force)
        {
            var safeArea = Screen.safeArea;
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            if (force == false && screenSize == lastScreenSize && safeArea == lastSafeArea)
                return;

            target.anchorMin = new Vector2((edges & ESafeEdges.Left) != 0 ? safeArea.xMin / screenSize.x : 0f, (edges & ESafeEdges.Bottom) != 0 ? safeArea.yMin / screenSize.y : 0f);
            target.anchorMax = new Vector2((edges & ESafeEdges.Right) != 0 ? safeArea.xMax / screenSize.x : 1f, (edges & ESafeEdges.Top) != 0 ? safeArea.yMax / screenSize.y : 1f);
            target.offsetMin = Vector2.zero;
            target.offsetMax = Vector2.zero;

            lastScreenSize = screenSize;
            lastSafeArea = safeArea;
        }

#endif
    }
}