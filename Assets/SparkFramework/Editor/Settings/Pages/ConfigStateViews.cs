using System;
using UnityEditor;
using UnityEngine.UIElements;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// 配置资产冲突或缺失时替换页面内容的视图。
    /// </summary>
    internal static class ConfigStateViews
    {
        public static VisualElement CreateConflictView(string uiDirectory, string assetName, string[] paths)
        {
            var view = CreateView(uiDirectory, "ConfigConflictPage.uxml");
            view.Q<Label>("conflict-title").text = $"项目内存在 {paths.Length} 份 {assetName}";

            var rowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{uiDirectory}/Pages/ConflictRow.uxml");
            var list = view.Q("conflict-list");
            foreach (var path in paths)
            {
                var row = rowTree.Instantiate();
                row.Q<Label>("conflict-path").text = path;
                row.Q<Button>().clicked += () => EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(path));
                list.Add(row);
            }

            return view;
        }

        public static VisualElement CreateMissingView(string uiDirectory, string assetName, Action create)
        {
            var view = CreateView(uiDirectory, "ConfigMissingPage.uxml");
            view.Q<Label>("missing-title").text = $"项目内未发现 {assetName}";
            view.Q<Button>("create-button").clicked += create;
            return view;
        }

        private static VisualElement CreateView(string uiDirectory, string fileName)
        {
            var view = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{uiDirectory}/Pages/{fileName}").Instantiate();
            view.AddToClassList("spark-page__view");
            return view;
        }
    }
}
