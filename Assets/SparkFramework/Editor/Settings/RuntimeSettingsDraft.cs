using System;
using System.Linq;
using Spark.Runtime.ScriptableObject;
using UnityEditor;
using UnityEngine;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// 为 Runtime 分组管理独立草稿和真实配置资产。
    /// </summary>
    internal sealed class RuntimeSettingsDraft : IDisposable
    {
        private string sourceState;
        private FrameworkSettings baseline;
        private FrameworkSettings draft;

        public event Action Changed;

        public FrameworkSettings Source { get; private set; }
        public string[] Paths { get; private set; } = Array.Empty<string>();
        public FrameworkSettings Value => draft;
        public SerializedObject Properties { get; private set; }
        public bool IsDirty => draft != null && EditorJsonUtility.ToJson(draft) != EditorJsonUtility.ToJson(baseline);

        public static string[] FindPaths()
        {
            return AssetDatabase.FindAssets("t:FrameworkSettings", new string[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
        }

        public bool Refresh()
        {
            var paths = FindPaths();
            var pathsChanged = Paths.SequenceEqual(paths) == false;
            Paths = paths;
            if (IsDirty)
                return pathsChanged;

            var source = paths.Length == 1 ? AssetDatabase.LoadAssetAtPath<FrameworkSettings>(paths[0]) : null;
            var state = source != null ? EditorJsonUtility.ToJson(source) : null;
            if (source == Source && state == sourceState)
                return pathsChanged;

            Load(source);
            return true;
        }

        public void Apply()
        {
            if (Properties.ApplyModifiedPropertiesWithoutUndo())
                NotifyChanged();
        }

        public void NotifyChanged()
        {
            Changed?.Invoke();
        }

        public bool TrySave(out string error)
        {
            var paths = FindPaths();
            if (Source == null || paths.Length != 1 || AssetDatabase.GetAssetPath(Source) != paths[0]
                || EditorJsonUtility.ToJson(Source) != sourceState)
            {
                error = "框架配置已在面板外变更，请放弃草稿后重新加载。";
                return false;
            }

            if (SavePage.ResolveDirectory(draft.Save.SlotDirectory) == null)
            {
                error = "无法解析存档目录。";
                return false;
            }

            if (AssetDatabase.IsOpenForEdit(Source) == false)
            {
                error = "框架配置文件不可写。";
                return false;
            }

            const string encryptionKeyPath = "save.encryptionKey";
            using var draftKey = Properties.FindProperty(encryptionKeyPath);
            var key = draftKey.stringValue;
            var trimmedKey = key.Trim();
            var previous = UnityEngine.Object.Instantiate(Source);
            try
            {
                EditorUtility.CopySerializedManagedFieldsOnly(draft, Source);
                if (key != trimmedKey)
                {
                    using var serialized = new SerializedObject(Source);
                    using var sourceKey = serialized.FindProperty(encryptionKeyPath);
                    sourceKey.stringValue = trimmedKey;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                EditorUtility.SetDirty(Source);
                AssetDatabase.SaveAssetIfDirty(Source);
                if (EditorUtility.IsDirty(Source))
                {
                    EditorUtility.CopySerializedManagedFieldsOnly(previous, Source);
                    error = "写入框架配置失败。";
                    return false;
                }
            }
            catch
            {
                EditorUtility.CopySerializedManagedFieldsOnly(previous, Source);
                throw;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(previous);
            }

            if (key != trimmedKey)
            {
                draftKey.stringValue = trimmedKey;
                Properties.ApplyModifiedPropertiesWithoutUndo();
            }

            sourceState = EditorJsonUtility.ToJson(Source);
            EditorUtility.CopySerialized(draft, baseline);
            error = null;
            return true;
        }

        public void Discard()
        {
            Load(null);
            Refresh();
        }

        public void Dispose()
        {
            Load(null);
        }

        private void Load(FrameworkSettings source)
        {
            Properties?.Dispose();
            if (draft != null)
            {
                UnityEngine.Object.DestroyImmediate(draft);
                UnityEngine.Object.DestroyImmediate(baseline);
            }

            Source = source;
            sourceState = source != null ? EditorJsonUtility.ToJson(source) : null;
            draft = source != null ? UnityEngine.Object.Instantiate(source) : null;
            baseline = source != null ? UnityEngine.Object.Instantiate(source) : null;
            if (draft != null)
            {
                draft.hideFlags = HideFlags.HideAndDontSave & ~HideFlags.NotEditable;
                // 基准与草稿同时解析资源引用，资源失效本身不会被记作编辑。
                baseline.hideFlags = draft.hideFlags;
            }

            Properties = draft != null ? new SerializedObject(draft) : null;
        }
    }
}
