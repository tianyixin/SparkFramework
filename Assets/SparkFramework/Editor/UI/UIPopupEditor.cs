using Spark.Runtime.UI;
using UnityEditor;
using UnityEngine;

namespace Spark.Editor.UI
{
    /// <summary>
    /// 根据 Popup 模态配置维护其背景遮罩对象。
    /// </summary>
    [CustomEditor(typeof(UIPopup), true)]
    internal sealed class UIPopupEditor : UIWindowEditor
    {
        private const string MaskPrefabGuid = "5f7eeed5ec4b82c439f58072b5db0b6b";
        private const string MaskObjectName = "PopupMask";

        private SerializedProperty enableMask;

        protected override void OnEnable()
        {
            base.OnEnable();
            enableMask = serializedObject.FindProperty("enableMask");
        }

        public override void OnInspectorGUI()
        {
            if (CanEditFeatures == false)
            {
                base.OnInspectorGUI();
                return;
            }

            var popup = (UIPopup)target;
            SyncMask(popup);
            var wasEnabled = enableMask.boolValue;
            var undoGroup = Undo.GetCurrentGroup();
            base.OnInspectorGUI();

            if (enableMask.boolValue == wasEnabled)
                return;

            if (enableMask.boolValue)
                EnsureMask(popup);
            else
                RemoveMask(popup);

            Undo.CollapseUndoOperations(undoGroup);
        }

        protected override bool IsFeatureProperty(string propertyPath)
        {
            return propertyPath == "enableMask" || base.IsFeatureProperty(propertyPath);
        }

        private static void EnsureMask(UIPopup popup)
        {
            var popupMask = popup.GetComponent<PopupMask>() ?? Undo.AddComponent<PopupMask>(popup.gameObject);
            var maskObject = GetBoundMaskObject(popup, popupMask) ?? popup.transform.Find(MaskObjectName)?.gameObject ?? CreateMaskObject(popup);
            AssignMaskObject(popupMask, maskObject);

            SetMaskObjectActive(maskObject, true);
            MoveMaskObjectFirst(maskObject);
            MoveAboveWindow(popup, popupMask);
        }

        private static GameObject CreateMaskObject(UIPopup popup)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(MaskPrefabGuid));
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, popup.transform);
            Undo.RegisterCreatedObjectUndo(instance, "创建 PopupMask");
            return instance;
        }

        private static GameObject GetBoundMaskObject(UIPopup popup, PopupMask popupMask)
        {
            using var maskSerializedObject = new SerializedObject(popupMask);
            var maskObject = maskSerializedObject.FindProperty("maskObj").objectReferenceValue as GameObject;
            return maskObject != null && maskObject.transform.parent == popup.transform ? maskObject : null;
        }

        private static void AssignMaskObject(PopupMask popupMask, GameObject maskObject)
        {
            var maskSerializedObject = new SerializedObject(popupMask);
            var maskProperty = maskSerializedObject.FindProperty("maskObj");
            if (maskProperty.objectReferenceValue == maskObject)
                return;

            maskProperty.objectReferenceValue = maskObject;
            maskSerializedObject.ApplyModifiedProperties();
        }

        private static void SetMaskObjectActive(GameObject maskObject, bool active)
        {
            if (maskObject.activeSelf == active)
                return;

            Undo.RecordObject(maskObject, active ? "启用 PopupMask" : "禁用 PopupMask");
            maskObject.SetActive(active);
            PrefabUtility.RecordPrefabInstancePropertyModifications(maskObject);
        }

        private static void MoveMaskObjectFirst(GameObject maskObject)
        {
            if (maskObject.transform.GetSiblingIndex() == 0)
                return;

            Undo.RecordObject(maskObject.transform, "配置 PopupMask");
            maskObject.transform.SetAsFirstSibling();
        }

        private static void RemoveMask(UIPopup popup)
        {
            var popupMask = popup.GetComponent<PopupMask>();
            if (popupMask == null)
                return;

            var maskObject = GetBoundMaskObject(popup, popupMask);
            Undo.DestroyObjectImmediate(popupMask);
            if (maskObject != null)
                Undo.DestroyObjectImmediate(maskObject);
        }

        private void SyncMask(UIPopup popup)
        {
            serializedObject.Update();
            var popupMask = popup.GetComponent<PopupMask>();
            var maskObject = popupMask != null ? GetBoundMaskObject(popup, popupMask) : null;
            if (maskObject == null)
            {
                if (enableMask.boolValue)
                {
                    enableMask.boolValue = false;
                    serializedObject.ApplyModifiedProperties();
                }

                return;
            }

            SetMaskObjectActive(maskObject, enableMask.boolValue);
            if (enableMask.boolValue)
            {
                MoveAboveWindow(popup, popupMask);
                MoveMaskObjectFirst(maskObject);
            }
        }
    }
}
