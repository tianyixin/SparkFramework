using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using YooAsset.Editor;
using Object = UnityEngine.Object;

namespace Spark.Editor
{
    /// <summary>
    /// 提供资源引用编辑共用的 Resources 路径和资源包菜单。
    /// </summary>
    internal static class AssetReferenceEditorUtility
    {
        private const string DefaultPackageLabel = "默认包";
        internal const string ResourcesLabel = "Resources";
        private const string ResourcesFolder = "/Resources/";

        private static BundleCollectorSetting collectorSetting;
        private static bool collectorSettingResolved;

        static AssetReferenceEditorUtility()
        {
            EditorApplication.projectChanged += () => collectorSettingResolved = false;
        }

        // 资源引用只允许指向 Assets 下非 Editor 目录中的资源。
        internal static bool IsProjectAsset(Object asset)
        {
            var path = AssetDatabase.GetAssetPath(asset);
            return path.StartsWith("Assets/", StringComparison.Ordinal) && IsInEditorDirectory(path) == false;
        }

        internal static void LogEditorReference(string fieldName, string guid, string path)
        {
            Debug.LogError($"[Spark.Editor]字段「{fieldName}」引用的资源位于 Editor 目录，无法被加载：{path}（GUID：{guid}）");
        }

        internal static bool IsInEditorDirectory(string path)
        {
            return path.IndexOf("/Editor/", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal static string GetResourcesPath(string assetPath)
        {
            var index = assetPath.LastIndexOf(ResourcesFolder, StringComparison.Ordinal);
            if (index < 0 || IsInEditorDirectory(assetPath))
                return string.Empty;

            var path = assetPath.Substring(index + ResourcesFolder.Length);
            return path.Substring(0, path.Length - Path.GetExtension(path).Length);
        }

        internal static (string Label, bool Centered) GetPackageLabel(string packageName, bool mixed)
        {
            if (mixed)
                return ("—", false);
            if (string.IsNullOrEmpty(packageName))
                return (DefaultPackageLabel, true);

            var label = GetConfiguredPackages().Any(package => package.PackageName == packageName) ? GetExplicitPackageLabel(packageName) : $"{packageName}（已失效）";
            return (label, false);
        }

        internal static void ShowPackageMenu(Rect position, string packageName, bool mixed, Action<string> onSelected)
        {
            var packages = GetConfiguredPackages();
            var followsDefault = string.IsNullOrEmpty(packageName);
            var menu = new GenericMenu();
            AddOption(DefaultPackageLabel, string.Empty);
            if (packages.Count >= 2 || followsDefault == false || mixed)
            {
                foreach (var package in packages)
                {
                    AddOption(GetExplicitPackageLabel(package.PackageName), package.PackageName);
                }
            }

            menu.DropDown(position);
            return;

            void AddOption(string optionLabel, string value)
            {
                menu.AddItem(new GUIContent(optionLabel), mixed == false && (packageName ?? string.Empty) == value, () => onSelected.Invoke(value));
            }
        }

        internal static void ShowResourcesMenu(Rect position, bool isChecked)
        {
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent(ResourcesLabel), isChecked, () => { });
            menu.DropDown(position);
        }

        private static string GetExplicitPackageLabel(string packageName)
        {
            return packageName == DefaultPackageLabel ? $"{packageName}（指定包）" : packageName;
        }

        private static IReadOnlyList<BundleCollectorPackage> GetConfiguredPackages()
        {
            if (collectorSettingResolved == false)
            {
                var guids = AssetDatabase.FindAssets($"t:{nameof(BundleCollectorSetting)}");
                collectorSetting = guids.Length == 1 ? AssetDatabase.LoadAssetAtPath<BundleCollectorSetting>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
                collectorSettingResolved = true;
            }

            return collectorSetting != null ? collectorSetting.Packages : Array.Empty<BundleCollectorPackage>();
        }
    }
}
