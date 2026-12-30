using System;
using Spark.Runtime.UI;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Spark.Editor.UI
{
    /// <summary>
    /// 根据窗口开关维护动画和安全区组件。
    /// </summary>
    [CustomEditor(typeof(UIWindow), true)]
    internal class UIWindowEditor : UnityEditor.Editor
    {
        private SerializedProperty enableAnimation;
        private SerializedProperty enableSafeArea;

        protected bool CanEditFeatures => EditorApplication.isPlayingOrWillChangePlaymode == false && EditorUtility.IsPersistent(target) == false;

        protected virtual void OnEnable()
        {
            enableAnimation = serializedObject.FindProperty("enableAnimation");
            enableSafeArea = serializedObject.FindProperty("enableSafeArea");
        }

        public override void OnInspectorGUI()
        {
            if (CanEditFeatures == false)
            {
                DrawInspectorWithReadOnlyFeatures();
                return;
            }

            serializedObject.Update();
            var window = (UIWindow)target;
            SyncComponentToggle<UIAnimation>(window, enableAnimation);
            SyncComponentToggle<SafeAreaAdapter>(window, enableSafeArea);
            serializedObject.ApplyModifiedProperties();

            var animationWasEnabled = enableAnimation.boolValue;
            var safeAreaWasEnabled = enableSafeArea.boolValue;
            var undoGroup = Undo.GetCurrentGroup();
            if (DrawDefaultInspector() == false)
                return;

            var animationEnabled = enableAnimation.boolValue;
            var safeAreaEnabled = enableSafeArea.boolValue;
            if (animationEnabled == animationWasEnabled && safeAreaEnabled == safeAreaWasEnabled)
                return;

            if (animationEnabled != animationWasEnabled)
                ApplyComponentToggle<UIAnimation>(window, animationEnabled);
            if (safeAreaEnabled != safeAreaWasEnabled)
                ApplyComponentToggle<SafeAreaAdapter>(window, safeAreaEnabled);

            Undo.CollapseUndoOperations(undoGroup);
        }

        protected virtual bool IsFeatureProperty(string propertyPath)
        {
            return propertyPath == "enableAnimation" || propertyPath == "enableSafeArea";
        }

        private void DrawInspectorWithReadOnlyFeatures()
        {
            serializedObject.Update();
            using var property = serializedObject.GetIterator();
            var enterChildren = true;
            while (property.NextVisible(enterChildren))
            {
                using (new EditorGUI.DisabledScope(property.propertyPath == "m_Script" || IsFeatureProperty(property.propertyPath)))
                {
                    EditorGUILayout.PropertyField(property, true);
                }

                enterChildren = false;
            }

            serializedObject.ApplyModifiedProperties();
        }

        protected static void MoveAboveWindow(UIWindow window, Component component)
        {
            var components = window.GetComponents<Component>();
            var componentIndex = Array.IndexOf(components, component);
            var windowIndex = Array.IndexOf(components, window);
            while (componentIndex > windowIndex)
            {
                if (ComponentUtility.MoveComponentUp(component) == false)
                    break;

                components = window.GetComponents<Component>();
                componentIndex = Array.IndexOf(components, component);
                windowIndex = Array.IndexOf(components, window);
            }
        }

        private static void SyncComponentToggle<T>(UIWindow window, SerializedProperty toggle) where T : Component
        {
            if (toggle.boolValue == false)
                return;

            var component = window.GetComponent<T>();
            if (component == null)
                toggle.boolValue = false;
            else
                MoveAboveWindow(window, component);
        }

        private static void ApplyComponentToggle<T>(UIWindow window, bool enabled) where T : Component
        {
            var component = window.GetComponent<T>();
            if (enabled)
            {
                if (component == null)
                    component = Undo.AddComponent<T>(window.gameObject);

                MoveAboveWindow(window, component);
            }
            else if (component != null)
                Undo.DestroyObjectImmediate(component);
        }
    }
}
