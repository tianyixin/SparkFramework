using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Spark.Runtime.ScriptableObject;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using YooAsset;

namespace Spark.Editor.Toolbar
{
    /// <summary>
    /// 在主工具栏提供场景启动、场景切换、编辑器资源模式和播放倍率控制。
    /// </summary>
    [InitializeOnLoad]
    internal static class SparkQuickToolbar
    {
        private const string DevelopmentSceneDirectory = "Assets/Scenes";
        private const string LaunchTargetKey = "Spark.QuickToolbar.LaunchTarget";
        private const string PreviousStartSceneKey = "Spark.QuickToolbar.PreviousStartScene";
        private const string AssetModeKey = "Spark.QuickToolbar.AssetMode";
        private const string OriginalTimeScaleKey = "Spark.QuickToolbar.OriginalTimeScale";
        private const string TimeScaleChangedKey = "Spark.QuickToolbar.TimeScaleChanged";
        private const float ButtonSpacing = 8f;
        private const float PlayControlsSpacing = 12f;
        private const double RefreshInterval = 0.1;

        private static readonly EPlayMode[] assetModes =
        {
            EPlayMode.EditorSimulateMode,
            EPlayMode.OfflinePlayMode,
            EPlayMode.HostPlayMode,
            EPlayMode.WebPlayMode
        };

        private static readonly float[] timeScales = { 0f, 0.25f, 0.5f, 1f, 2f, 4f, 8f };
        private static readonly EditorToolbarButton launchButton = new EditorToolbarButton("快速启动", QuickLaunch);
        private static readonly EditorToolbarDropdown sceneDropdown = new EditorToolbarDropdown("切换场景", ShowSceneMenu);
        private static readonly EditorToolbarDropdown assetModeDropdown = new EditorToolbarDropdown(ShowAssetModeMenu);
        private static readonly EditorToolbarDropdown timeScaleDropdown = new EditorToolbarDropdown(ShowTimeScaleMenu);
        private static readonly EditorToolbarButton resetButton = new EditorToolbarButton("重置", () => SetTimeScale(1f));
        private static readonly VisualElement sceneControls = CreateGroup(assetModeDropdown, launchButton, sceneDropdown);
        private static readonly VisualElement rightControls = CreateGroup(timeScaleDropdown, resetButton);
        private static SceneAsset launchScene;
        private static double nextRefresh;
        private static bool launchSceneNeedsRefresh = true;

        private static bool IsEditing => EditorApplication.isPlaying == false && EditorApplication.isPlayingOrWillChangePlaymode == false;
        private static bool IsPlaying => EditorApplication.isPlaying && EditorApplication.isPlayingOrWillChangePlaymode;

        static SparkQuickToolbar()
        {
            launchButton.style.marginLeft = 64f;
            launchButton.style.whiteSpace = WhiteSpace.NoWrap;
            launchButton.style.minWidth = 64f;
            launchButton.style.unityTextAlign = TextAnchor.MiddleCenter;
            sceneControls.style.marginRight = PlayControlsSpacing;
            rightControls.style.marginLeft = PlayControlsSpacing;
            StyleDropdown(sceneDropdown, 80f, 88f);
            var sceneArrow = sceneDropdown.Q(className: "unity-icon-arrow");
            if (sceneArrow != null)
            {
                sceneArrow.style.width = 8f;
                sceneArrow.style.minWidth = 8f;
                sceneArrow.style.marginLeft = 0f;
                sceneArrow.style.marginRight = 0f;
            }
            StyleDropdown(timeScaleDropdown, 54f, 100f);
            AssetSettings.EditorPlayMode = (EPlayMode)SessionState.GetInt(AssetModeKey, (int)EPlayMode.EditorSimulateMode);
            RefreshAssetMode();
            assetModeDropdown.style.width = StyleKeyword.Auto;
            assetModeDropdown.style.maxWidth = StyleKeyword.None;
            assetModeDropdown.style.flexShrink = 0f;
            var assetModeLabel = assetModeDropdown.Q(className: "unity-editor-toolbar-element__label");
            if (assetModeLabel != null)
                assetModeLabel.style.whiteSpace = WhiteSpace.NoWrap;

            resetButton.style.whiteSpace = WhiteSpace.NoWrap;
            resetButton.tooltip = "将游戏速度设为 1×";
            EditorBuildSettings.sceneListChanged += InvalidateLaunchScene;
            EditorApplication.projectChanged += InvalidateLaunchScene;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += Update;
            EditorApplication.quitting += RestoreStartScene;
            AssemblyReloadEvents.beforeAssemblyReload += Detach;
        }

        private static VisualElement CreateGroup(params VisualElement[] buttons)
        {
            var group = new VisualElement();
            group.style.flexDirection = FlexDirection.Row;
            group.style.alignItems = Align.Center;
            group.style.flexShrink = 0f;
            foreach (var button in buttons)
            {
                StyleButton(button);
                if (group.childCount > 0)
                    button.style.marginLeft = ButtonSpacing;

                group.Add(button);
            }
            return group;
        }

        private static void StyleButton(VisualElement button)
        {
            button.style.height = 19.5f;
            button.style.minHeight = 19.5f;
            button.style.marginTop = 0f;
            button.style.marginBottom = 0f;
            button.style.marginLeft = 0f;
            button.style.marginRight = 0f;
            button.style.paddingLeft = 8f;
            button.style.paddingRight = 8f;
            button.style.fontSize = 11f;
            button.style.unityFontStyleAndWeight = FontStyle.Bold;
            var label = button.Q(className: "unity-editor-toolbar-element__label");
            if (label != null)
                label.style.unityFontStyleAndWeight = FontStyle.Bold;
        }

        private static void StyleDropdown(EditorToolbarDropdown dropdown, float minWidth, float maxWidth)
        {
            dropdown.style.minWidth = minWidth;
            dropdown.style.maxWidth = maxWidth;
            var label = dropdown.Q(className: "unity-editor-toolbar-element__label");
            if (label == null)
                return;

            label.style.flexGrow = 1f;
            label.style.flexShrink = 1f;
            label.style.marginRight = 5f;
            label.style.overflow = Overflow.Hidden;
            label.style.textOverflow = TextOverflow.Ellipsis;
            label.style.whiteSpace = WhiteSpace.NoWrap;
        }

        private static void Detach()
        {
            sceneControls.RemoveFromHierarchy();
            rightControls.RemoveFromHierarchy();
        }

        private static void Update()
        {
            var now = EditorApplication.timeSinceStartup;
            if (now < nextRefresh)
                return;

            nextRefresh = now + RefreshInterval;
            if (IsEditing)
                RestoreStartScene();

            if (launchSceneNeedsRefresh)
                RefreshLaunchScene();

            RefreshControls();
            MainToolbarAdapter.Attach(sceneControls, rightControls);
        }

        private static void RefreshControls()
        {
            var scale = FormatTimeScale(Time.timeScale);
            if (timeScaleDropdown.text != scale)
            {
                timeScaleDropdown.text = scale;
                timeScaleDropdown.tooltip = scale;
            }

            sceneControls.SetEnabled(IsEditing);
            launchButton.SetEnabled(launchScene != null);
            assetModeDropdown.SetEnabled(IsEditing);
            timeScaleDropdown.SetEnabled(IsPlaying);
            resetButton.SetEnabled(IsPlaying);
        }

        private static void InvalidateLaunchScene()
        {
            launchSceneNeedsRefresh = true;
        }

        private static void RefreshLaunchScene()
        {
            launchSceneNeedsRefresh = false;
            var path = Array.Find(EditorBuildSettings.scenes, scene => scene.enabled)?.path;
            launchScene = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            launchButton.tooltip = launchScene != null ? $"启动场景：{launchScene.name}\n{path}" : "Build Settings 中没有可用的默认启动场景";
        }

        private static void QuickLaunch()
        {
            if (IsEditing == false)
                return;

            RefreshLaunchScene();
            if (launchScene == null || EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
                return;

            var previous = EditorSceneManager.playModeStartScene;
            var previousGuid = previous == null ? string.Empty : AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(previous));
            var targetGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(launchScene));
            SessionState.SetString(PreviousStartSceneKey, previousGuid);
            SessionState.SetString(LaunchTargetKey, targetGuid);
            EditorSceneManager.playModeStartScene = launchScene;
            EditorApplication.EnterPlaymode();
        }

        private static void RestoreStartScene()
        {
            var targetGuid = SessionState.GetString(LaunchTargetKey, string.Empty);
            if (string.IsNullOrEmpty(targetGuid))
                return;

            var current = EditorSceneManager.playModeStartScene;
            var targetPath = AssetDatabase.GUIDToAssetPath(targetGuid);
            if (current == null || AssetDatabase.GetAssetPath(current) == targetPath)
            {
                var previousPath = AssetDatabase.GUIDToAssetPath(SessionState.GetString(PreviousStartSceneKey, string.Empty));
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previousPath) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previousPath);
            }

            SessionState.EraseString(LaunchTargetKey);
            SessionState.EraseString(PreviousStartSceneKey);
        }

        private static void ShowSceneMenu()
        {
            if (IsEditing == false)
                return;

            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var buildPaths = new List<string>();
            var developmentPaths = new List<string>();
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled && AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path) != null && seenPaths.Add(scene.path))
                    buildPaths.Add(scene.path);
            }

            if (AssetDatabase.IsValidFolder(DevelopmentSceneDirectory))
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Scene", new string[] { DevelopmentSceneDirectory }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (seenPaths.Add(path))
                        developmentPaths.Add(path);
                }
                developmentPaths.Sort(StringComparer.OrdinalIgnoreCase);
            }

            var active = SceneManager.GetActiveScene();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var duplicateNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in seenPaths)
            {
                var sceneName = Path.GetFileNameWithoutExtension(path);
                if (names.Add(sceneName) == false)
                    duplicateNames.Add(sceneName);
            }

            var menu = new GenericMenu();
            AddScenes(buildPaths);
            if (buildPaths.Count > 0 && developmentPaths.Count > 0)
                menu.AddSeparator(string.Empty);
            AddScenes(developmentPaths);
            if (seenPaths.Contains(active.path) == false)
            {
                var activeName = string.IsNullOrEmpty(active.name) ? "未命名场景" : active.name;
                menu.AddDisabledItem(new GUIContent($"当前场景：{activeName}"), true);
            }
            menu.DropDown(sceneDropdown.worldBound);

            void AddScenes(List<string> paths)
            {
                foreach (var path in paths)
                {
                    var sceneName = Path.GetFileNameWithoutExtension(path);
                    var text = duplicateNames.Contains(sceneName) ? $"{sceneName} ({path.Replace("/", " › ")})" : sceneName;
                    var isActive = string.Equals(active.path, path, StringComparison.OrdinalIgnoreCase);
                    menu.AddItem(new GUIContent(text), isActive, () => SwitchScene(path));
                }
            }
        }

        private static void SwitchScene(string path)
        {
            if (IsEditing == false || string.Equals(SceneManager.GetActiveScene().path, path, StringComparison.OrdinalIgnoreCase))
                return;

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
                return;

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var sceneView = SceneView.lastActiveSceneView;
            if (scene.IsValid() && sceneView != null)
                sceneView.ShowNotification(new GUIContent($"已切换到 {scene.name}"), 1.5);
        }

        private static void ShowAssetModeMenu()
        {
            if (IsEditing == false)
                return;

            var menu = new GenericMenu();
            foreach (var mode in assetModes)
            {
                menu.AddItem(new GUIContent(mode.ToString()), mode == AssetSettings.EditorPlayMode, () => SetAssetMode(mode));
            }
            menu.DropDown(assetModeDropdown.worldBound);
        }

        private static void SetAssetMode(EPlayMode mode)
        {
            if (IsEditing == false)
                return;

            AssetSettings.EditorPlayMode = mode;
            SessionState.SetInt(AssetModeKey, (int)mode);
            RefreshAssetMode();
        }

        private static void RefreshAssetMode()
        {
            var current = AssetSettings.EditorPlayMode;
            var mode = Array.Find(assetModes, mode => mode == current);
            assetModeDropdown.text = $"资源模式：{mode}";
            assetModeDropdown.tooltip = assetModeDropdown.text;
        }

        private static void ShowTimeScaleMenu()
        {
            if (IsPlaying == false)
                return;

            var current = Time.timeScale;
            var menu = new GenericMenu();
            foreach (var scale in timeScales)
            {
                menu.AddItem(new GUIContent(FormatTimeScale(scale)), scale == current, () => SetTimeScale(scale));
            }
            menu.DropDown(timeScaleDropdown.worldBound);
        }

        private static void SetTimeScale(float scale)
        {
            if (IsPlaying == false)
                return;

            SessionState.SetBool(TimeScaleChangedKey, true);
            Time.timeScale = scale;
            RefreshControls();
        }

        private static string FormatTimeScale(float scale)
        {
            return $"{scale.ToString("G", CultureInfo.InvariantCulture)}×";
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
                SessionState.SetFloat(OriginalTimeScaleKey, Time.timeScale);
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                RestoreStartScene();
                if (SessionState.GetBool(TimeScaleChangedKey, false))
                    Time.timeScale = SessionState.GetFloat(OriginalTimeScaleKey, 1f);

                SessionState.EraseBool(TimeScaleChangedKey);
                SessionState.EraseFloat(OriginalTimeScaleKey);
            }

            RefreshControls();
        }
    }
}
