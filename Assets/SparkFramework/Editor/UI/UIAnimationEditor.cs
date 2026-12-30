using System;
using System.Collections.Generic;
using System.Reflection;
using Spark.Runtime.Extensions;
using Spark.Runtime.UI;
using UnityEditor;
using UnityEngine;

namespace Spark.Editor.UI
{
    /// <summary>
    /// 提供界面动画片段的具体类型选择与参数编辑。
    /// </summary>
    [CustomEditor(typeof(UIAnimation))]
    internal sealed class UIAnimationEditor : UnityEditor.Editor
    {
        private static readonly Type[] clipTypes = GetClipTypes();

        private SerializedProperty openAnimation;
        private SerializedProperty closeAnimation;

        private void OnEnable()
        {
            openAnimation = serializedObject.FindProperty("openAnimation");
            closeAnimation = serializedObject.FindProperty("closeAnimation");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "openAnimation", "closeAnimation");
            DrawClip(openAnimation);
            DrawClip(closeAnimation);
            serializedObject.ApplyModifiedProperties();
        }

        private void DrawClip(SerializedProperty property)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(property.displayName);

            var currentType = property.managedReferenceValue?.GetType();
            if (EditorGUILayout.DropdownButton(new GUIContent(currentType?.NiceFullName() ?? "None"), FocusType.Keyboard))
                ShowTypeMenu(property, currentType);

            EditorGUILayout.EndHorizontal();

            if (currentType != null)
            {
                EditorGUI.indentLevel++;
                var child = property.Copy();
                var end = child.GetEndProperty();
                var enterChildren = true;
                while (child.NextVisible(enterChildren) && SerializedProperty.EqualContents(child, end) == false)
                {
                    EditorGUILayout.PropertyField(child, true);
                    enterChildren = false;
                }
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.EndVertical();
        }

        private void ShowTypeMenu(SerializedProperty property, Type currentType)
        {
            var propertyPath = property.propertyPath;
            var menu = new GenericMenu();
            if (currentType == null)
                menu.AddDisabledItem(new GUIContent("None"), true);
            else
                menu.AddItem(new GUIContent("None"), false, () => SetClip(propertyPath, null));

            foreach (var clipType in clipTypes)
            {
                var type = clipType;
                if (type == currentType)
                    menu.AddDisabledItem(new GUIContent(type.NiceFullName()), true);
                else
                    menu.AddItem(new GUIContent(type.NiceFullName()), false, () => SetClip(propertyPath, type));
            }

            menu.ShowAsContext();
        }

        private void SetClip(string propertyPath, Type type)
        {
            serializedObject.Update();
            serializedObject.FindProperty(propertyPath).managedReferenceValue = type == null ? null : Activator.CreateInstance(type, true);
            serializedObject.ApplyModifiedProperties();
            Repaint();
        }

        private static Type[] GetClipTypes()
        {
            var types = new List<Type>();
            foreach (var type in TypeCache.GetTypesDerivedFrom<UIAnimationClip>())
            {
                if (type.IsAbstract || type.ContainsGenericParameters || type.IsSerializable == false)
                    continue;
                if (type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null) == null)
                    continue;

                types.Add(type);
            }

            types.Sort((left, right) => string.CompareOrdinal(left.NiceFullName(), right.NiceFullName()));
            return types.ToArray();
        }
    }
}
