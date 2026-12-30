using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spark.Editor.Toolbar
{
    /// <summary>
    /// 将快捷控件放到 Unity 2022.3 主工具栏的播放区两侧。
    /// </summary>
    internal static class MainToolbarAdapter
    {
        private static readonly System.Type toolbarType = typeof(EditorApplication).Assembly.GetType("UnityEditor.Toolbar");
        private static readonly FieldInfo toolbarField = toolbarType?.GetField("get", BindingFlags.Public | BindingFlags.Static);
        private static readonly FieldInfo rootField = toolbarType?.GetField("m_Root", BindingFlags.NonPublic | BindingFlags.Instance);
        private static bool warned;

        public static void Attach(VisualElement before, VisualElement after)
        {
            if (toolbarField == null || rootField == null)
            {
                WarnOnce();
                return;
            }

            if (toolbarField.GetValue(null) is not ScriptableObject toolbar || toolbar == null || rootField.GetValue(toolbar) is not VisualElement root)
                return;

            var playZone = root.Q("ToolbarZonePlayMode");
            var leftZone = root.Q("ToolbarZoneLeftAlign");
            var rightZone = root.Q("ToolbarZoneRightAlign");
            if (playZone == null || leftZone == null || rightZone == null)
            {
                WarnOnce();
                return;
            }

            AttachGroup(before, leftZone, true);
            AttachGroup(after, rightZone, false);

            void AttachGroup(VisualElement group, VisualElement host, bool isBefore)
            {
                var playBounds = host.WorldToLocal(playZone.worldBound);
                var hostWidth = host.layout.width;
                if ((hostWidth > 0f && playBounds.width > 0f && playBounds.height > 0f) == false || float.IsNaN(playBounds.xMin) || float.IsNaN(playBounds.yMin))
                    return;

                if (isBefore)
                    group.style.right = hostWidth - playBounds.xMin;
                else
                    group.style.left = playBounds.xMax;

                group.style.top = playBounds.yMin;
                group.style.height = playBounds.height;
                if (group.parent == host)
                    return;

                group.RemoveFromHierarchy();
                group.pickingMode = PickingMode.Ignore;
                group.style.position = Position.Absolute;
                group.styleSheets.Clear();
                var zoneStyleSheets = playZone.styleSheets;
                for (var i = 0; i < zoneStyleSheets.count; i++)
                {
                    group.styleSheets.Add(zoneStyleSheets[i]);
                }

                // 原生控件在后绘制，重叠时也优先接收点击。
                host.Insert(0, group);
            }
        }

        private static void WarnOnce()
        {
            if (warned)
                return;

            warned = true;
            Debug.LogWarning("[Spark.Editor]找不到主工具栏的布局区域，无法挂载快捷操作");
        }
    }
}
