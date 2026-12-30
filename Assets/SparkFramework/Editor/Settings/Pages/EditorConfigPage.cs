using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// 编辑器配置页面，管理项目的界面目录草稿。
    /// </summary>
    internal sealed class EditorConfigPage : SettingsPage
    {
        private SparkEditorSettings source;
        private string savedDirectory = string.Empty;
        private string draftDirectory = string.Empty;
        private TextField directoryField;

        internal event Action Changed;

        public override string Title => "编辑器配置";
        public override string Subtitle => "SparkEditorSettings · 仅编辑器使用";
        public override string AssetPath => source != null ? SparkEditorSettings.AssetPath : null;
        internal bool IsDirty => draftDirectory != savedDirectory;

        internal void Refresh()
        {
            if (IsDirty == false)
                Discard();
        }

        internal void Discard()
        {
            source = AssetDatabase.LoadAssetAtPath<SparkEditorSettings>(SparkEditorSettings.AssetPath);
            savedDirectory = source != null ? source.UIPrefabDirectory : string.Empty;
            draftDirectory = savedDirectory;
            directoryField?.SetValueWithoutNotify(draftDirectory);
        }

        internal bool TrySave(out string error)
        {
            if (AssetDatabase.IsValidFolder(draftDirectory) == false)
            {
                error = "UI 预制体目录不存在。";
                return false;
            }

            var current = AssetDatabase.LoadAssetAtPath<SparkEditorSettings>(SparkEditorSettings.AssetPath);
            if (current != source || (current != null && current.UIPrefabDirectory != savedDirectory))
            {
                error = "编辑器配置已在面板外变更，请放弃草稿后重新加载。";
                return false;
            }

            if (current == null)
            {
                if (AssetDatabase.LoadMainAssetAtPath(SparkEditorSettings.AssetPath) != null || File.Exists(SparkEditorSettings.AssetPath))
                {
                    error = "编辑器配置路径已被占用。";
                    return false;
                }

                if (AssetDatabase.IsValidFolder("Assets/Editor") == false)
                    AssetDatabase.CreateFolder("Assets", "Editor");

                var settings = ScriptableObject.CreateInstance<SparkEditorSettings>();
                settings.UIPrefabDirectory = draftDirectory;
                try
                {
                    AssetDatabase.CreateAsset(settings, SparkEditorSettings.AssetPath);
                }
                finally
                {
                    if (EditorUtility.IsPersistent(settings) == false)
                        UnityEngine.Object.DestroyImmediate(settings);
                }

                source = AssetDatabase.LoadAssetAtPath<SparkEditorSettings>(SparkEditorSettings.AssetPath);
                if (source == null)
                {
                    error = "创建编辑器配置失败。";
                    return false;
                }
            }
            else
            {
                if (AssetDatabase.IsOpenForEdit(current) == false)
                {
                    error = "编辑器配置文件不可写。";
                    return false;
                }

                current.UIPrefabDirectory = draftDirectory;
                try
                {
                    EditorUtility.SetDirty(current);
                    AssetDatabase.SaveAssetIfDirty(current);
                }
                catch
                {
                    current.UIPrefabDirectory = savedDirectory;
                    throw;
                }
                if (EditorUtility.IsDirty(current))
                {
                    current.UIPrefabDirectory = savedDirectory;
                    error = "写入编辑器配置失败。";
                    return false;
                }
            }

            savedDirectory = draftDirectory;
            error = null;
            return true;
        }

        protected override void Build(VisualElement root, string uiDirectory)
        {
            CloneLayout(root, uiDirectory, "EditorConfigPage.uxml");
            directoryField = root.Q<TextField>("ui-directory-field");
            directoryField.isReadOnly = true;
            directoryField.SetValueWithoutNotify(draftDirectory);
            var select = root.Q<Button>("select-directory-button");
            select.AddToClassList("spark-editable");
            select.clicked += SelectDirectory;
        }

        private void SelectDirectory()
        {
            var projectPath = Path.GetDirectoryName(Application.dataPath);
            var startPath = AssetDatabase.IsValidFolder(draftDirectory) ? Path.Combine(projectPath, draftDirectory) : Application.dataPath;
            var selectedPath = EditorUtility.OpenFolderPanel("选择 UI 预制体目录", startPath, string.Empty);
            if (string.IsNullOrEmpty(selectedPath))
                return;

            var relativePath = Path.GetRelativePath(projectPath, selectedPath).Replace('\\', '/');
            if ((relativePath != "Assets" && relativePath.StartsWith("Assets/", StringComparison.Ordinal) == false)
                || AssetDatabase.IsValidFolder(relativePath) == false)
            {
                EditorUtility.DisplayDialog("无法选择目录", "请选择当前项目 Assets 内的目录。", "确定");
                return;
            }

            draftDirectory = relativePath;
            directoryField.SetValueWithoutNotify(draftDirectory);
            Changed?.Invoke();
        }
    }
}
