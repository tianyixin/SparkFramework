using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Spark.Runtime.Asset;
using Spark.Runtime.Extensions;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using static Spark.Editor.AssetReferenceEditorUtility;

namespace Spark.Editor.Asset
{
    /// <summary>
    /// 在同一行编辑资源引用及其资源包。
    /// </summary>
    [CustomPropertyDrawer(typeof(AssetReference<>), true)]
    internal sealed class AssetReferenceDrawer : PropertyDrawer
    {
        private const string InvalidSubAssetName = "子资源名称为空或无法唯一定位";
        private const float FieldSpacing = 4f;
        private const float ObjectPickerWidth = 19f;

        // 按 Inspector 的序列化会话记录已提示的字段，重开后可再次提示。
        private static readonly ConditionalWeakTable<SerializedObject, HashSet<string>> reportedFields = new ConditionalWeakTable<SerializedObject, HashSet<string>>();
        private static GUIStyle defaultPackageStyle;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var packageWidth = Mathf.Min(96f, position.width * 0.22f);
            var packageRect = new Rect(position.xMax - packageWidth, position.y, packageWidth, position.height);
            var assetRect = position;
            assetRect.xMax = packageRect.xMin - FieldSpacing;

            label = EditorGUI.BeginProperty(position, label, property);
            DrawAssetField(assetRect, property, label, GetReferenceType());
            var resourcesLabel = GetResourcesLabel(property.FindPropertyRelative("resourcesPath"));
            if (resourcesLabel == null)
                DrawPackageField(packageRect, property.FindPropertyRelative("packageName"));
            else
                DrawResourcesField(packageRect, resourcesLabel);
            EditorGUI.EndProperty();
        }

        private Type GetReferenceType()
        {
            var type = fieldInfo.FieldType;
            if (type.IsArray)
                return type.GetElementType();
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
                return type.GetGenericArguments()[0];
            return type;
        }

        private static Type GetAssetType(Type referenceType)
        {
            while (referenceType.IsGenericType == false || referenceType.GetGenericTypeDefinition() != typeof(AssetReference<>))
            {
                referenceType = referenceType.BaseType;
            }

            return referenceType.GetGenericArguments()[0];
        }

        private static void DrawAssetField(Rect position, SerializedProperty property, GUIContent label, Type referenceType)
        {
            var assetGuid = property.FindPropertyRelative("assetGuid");
            var localFileId = property.FindPropertyRelative("localFileId");
            var subAssetName = property.FindPropertyRelative("subAssetName");
            var resourcesPath = property.FindPropertyRelative("resourcesPath");
            var packageName = property.FindPropertyRelative("packageName");
            var assetType = GetAssetType(referenceType);
            var mixed = assetGuid.hasMultipleDifferentValues || localFileId.hasMultipleDifferentValues;
            var hasReference = mixed == false && string.IsNullOrEmpty(assetGuid.stringValue) == false;
            var assetPath = hasReference ? AssetDatabase.GUIDToAssetPath(assetGuid.stringValue) : string.Empty;
            var isInEditor = IsInEditorDirectory(assetPath);
            if (isInEditor && reportedFields.GetOrCreateValue(property.serializedObject).Add(property.propertyPath))
                LogEditorReference(property.propertyPath, assetGuid.stringValue, assetPath);
            Object[] subAssets = null;
            var current = isInEditor ? null : ResolveAsset(assetPath, localFileId.longValue, assetType, out subAssets);
            var missing = hasReference && current == null;
            var invalidName = current != null && subAssets != null && HasUniqueName(current, assetType, subAssets) == false;

            if (invalidName)
                label = new GUIContent($"{label.text}（{InvalidSubAssetName}）", label.image, InvalidSubAssetName);

            var previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = Mathf.Min(previousLabelWidth, position.width * 0.34f);
            var objectRect = EditorGUI.PrefixLabel(position, label);
            EditorGUIUtility.labelWidth = previousLabelWidth;

            var previousMixed = EditorGUI.showMixedValue;
            EditorGUI.showMixedValue = mixed;
            EditorGUI.BeginChangeCheck();
            Object selected;
            using (new EditorGUI.IndentLevelScope(-EditorGUI.indentLevel))
            {
                selected = EditorGUI.ObjectField(objectRect, current, assetType, false);
            }
            var changed = EditorGUI.EndChangeCheck();
            EditorGUI.showMixedValue = previousMixed;

            if (missing && Event.current.type == EventType.Repaint)
                DrawMissingContent(objectRect, assetType, isInEditor ? assetPath : null);

            if (changed)
            {
                if (selected == null)
                    WriteReference(string.Empty, 0, string.Empty, string.Empty);
                else if (TryGetSelection(selected, assetType, assetType == typeof(GameObject), out var guid, out var fileId))
                    WriteReference(guid, fileId, fileId == 0 ? string.Empty : selected.name, GetResourcesPath(AssetDatabase.GetAssetPath(selected)));
            }
            else if (GUI.enabled && current != null)
            {
                if (subAssets != null && invalidName == false && (subAssetName.hasMultipleDifferentValues || subAssetName.stringValue != current.name))
                {
                    subAssetName.stringValue = current.name;
                    GUI.changed = true;
                }

                var currentResourcesPath = GetResourcesPath(AssetDatabase.GetAssetPath(current));
                if (resourcesPath.hasMultipleDifferentValues || resourcesPath.stringValue != currentResourcesPath)
                {
                    WriteResourcesPath(currentResourcesPath);
                    GUI.changed = true;
                }
            }

            void WriteReference(string guid, long fileId, string resourceName, string path)
            {
                assetGuid.stringValue = guid;
                localFileId.longValue = fileId;
                subAssetName.stringValue = resourceName;
                WriteResourcesPath(path);
            }

            void WriteResourcesPath(string path)
            {
                resourcesPath.stringValue = path;
                if (string.IsNullOrEmpty(path) == false)
                    packageName.stringValue = string.Empty;
            }
        }

        private static void DrawMissingContent(Rect position, Type assetType, string editorPath)
        {
            var contentRect = position;
            contentRect.width -= ObjectPickerWidth;
            if (contentRect.width <= 0f)
                return;

            // 只覆盖内容区的 None 显示，保留原生资源选择器的按钮和交互。
            var icon = EditorGUIUtility.ObjectContent(null, assetType).image;
            var content = new GUIContent($"Missing ({assetType.Name})", icon, editorPath == null ? null : $"引用的资源位于 Editor 目录：{editorPath}");
            var previousIconSize = EditorGUIUtility.GetIconSize();
            EditorGUIUtility.SetIconSize(new Vector2(12f, 12f));
            GUI.BeginGroup(contentRect);
            GUI.Label(new Rect(0f, 0f, position.width, position.height), content, EditorStyles.objectField);
            GUI.EndGroup();
            EditorGUIUtility.SetIconSize(previousIconSize);
        }

        private static Object ResolveAsset(string path, long fileId, Type assetType, out Object[] subAssets)
        {
            subAssets = null;
            if (string.IsNullOrEmpty(path))
                return null;

            if (fileId == 0)
            {
                var asset = AssetDatabase.LoadMainAssetAtPath(path);
                return assetType.IsInstanceOfType(asset) ? asset : null;
            }

            subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (var asset in subAssets)
            {
                if (assetType.IsInstanceOfType(asset) && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out _, out long candidateId) && candidateId == fileId)
                    return asset;
            }

            return null;
        }

        private static bool TryGetSelection(Object asset, Type assetType, bool prefabOnly, out string guid, out long fileId)
        {
            guid = null;
            fileId = 0;
            if (assetType == typeof(Object) || assetType == typeof(ScriptableObject) || typeof(Component).IsAssignableFrom(assetType))
            {
                Debug.LogError($"[Spark.Editor]不支持的引用类型：{assetType.NiceName()}，请指定具体资源类型");
                return false;
            }

            if (IsProjectAsset(asset) == false)
            {
                Debug.LogError($"[Spark.Editor]请选择 Assets 下非 Editor 目录中的资源：{AssetDatabase.GetAssetPath(asset)}");
                return false;
            }

            var isMainAsset = AssetDatabase.IsMainAsset(asset);
            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out guid, out fileId) == false || string.IsNullOrEmpty(guid)
                || (prefabOnly && (isMainAsset == false || PrefabUtility.IsPartOfPrefabAsset(asset) == false))
                || (isMainAsset == false && (fileId == 0 || AssetDatabase.IsSubAsset(asset) == false)))
            {
                Debug.LogError(prefabOnly ? "[Spark.Editor]请选择预制体资源" : "[Spark.Editor]请选择可引用的项目资源");
                return false;
            }

            if (isMainAsset)
                fileId = 0;
            else if (HasUniqueName(asset, assetType, AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(asset))) == false)
            {
                Debug.LogError($"[Spark.Editor]{InvalidSubAssetName}：{asset.name}");
                return false;
            }

            return true;
        }

        // 全部是 Resources 资源时返回 Resources 标签，部分是时返回 “—”，都不是时返回 null。
        private static string GetResourcesLabel(SerializedProperty resourcesPath)
        {
            if (resourcesPath.hasMultipleDifferentValues == false)
                return string.IsNullOrEmpty(resourcesPath.stringValue) ? null : ResourcesLabel;

            var targets = resourcesPath.serializedObject.targetObjects;
            var resourcesCount = 0;
            foreach (var target in targets)
            {
                using var serializedObject = new SerializedObject(target);
                if (string.IsNullOrEmpty(serializedObject.FindProperty(resourcesPath.propertyPath).stringValue) == false)
                    resourcesCount++;
            }

            return resourcesCount == targets.Length ? ResourcesLabel : "—";
        }

        private static bool HasUniqueName(Object asset, Type assetType, Object[] subAssets)
        {
            var assetName = asset.name;
            if (string.IsNullOrEmpty(assetName))
                return false;

            foreach (var candidate in subAssets)
            {
                if (candidate != asset && assetType.IsInstanceOfType(candidate) && candidate.name == assetName)
                    return false;
            }

            return true;
        }

        private static void DrawPackageField(Rect position, SerializedProperty packageName)
        {
            var storedName = packageName.stringValue;
            var mixed = packageName.hasMultipleDifferentValues;
            var (displayName, centered) = GetPackageLabel(storedName, mixed);
            var style = centered ? GetCenteredPackageStyle() : EditorStyles.popup;
            if (EditorGUI.DropdownButton(position, new GUIContent(displayName, $"资源包：{displayName}"), FocusType.Keyboard, style) == false)
                return;

            var targets = packageName.serializedObject.targetObjects;
            var propertyPath = packageName.propertyPath;
            ShowPackageMenu(position, storedName, mixed, value =>
            {
                using var serializedObject = new SerializedObject(targets);
                serializedObject.FindProperty(propertyPath).stringValue = value;
                serializedObject.ApplyModifiedProperties();
            });
        }

        private static void DrawResourcesField(Rect position, string displayName)
        {
            if (EditorGUI.DropdownButton(position, new GUIContent(displayName, $"资源包：{displayName}"), FocusType.Keyboard, GetCenteredPackageStyle()))
                ShowResourcesMenu(position, displayName == ResourcesLabel);
        }

        private static GUIStyle GetCenteredPackageStyle()
        {
            return defaultPackageStyle ??= new GUIStyle(EditorStyles.popup) { alignment = TextAnchor.MiddleCenter };
        }
    }
}
