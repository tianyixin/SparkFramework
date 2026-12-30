using UnityEngine;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// 保存项目级的 Spark 编辑器配置。
    /// </summary>
    internal sealed class SparkEditorSettings : ScriptableObject
    {
        internal const string AssetPath = "Assets/Editor/SparkEditorSettings.asset";

        [SerializeField] private string uiPrefabDirectory = string.Empty;

        internal string UIPrefabDirectory
        {
            get => uiPrefabDirectory;
            set => uiPrefabDirectory = value;
        }
    }
}
