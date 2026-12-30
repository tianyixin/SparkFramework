using System;
using System.Collections.Generic;
using System.IO;
using Spark.Runtime.ScriptableObject;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// Spark 框架配置面板窗口。
    /// </summary>
    internal sealed class SparkSettingsWindow : EditorWindow
    {
        private const string RuntimeAssetName = "FrameworkSettings";

        private static readonly SettingsNavItem[] navItems =
        {
            SettingsNavItem.Group("RUNTIME"),
            SettingsNavItem.Entry(ESettingsPage.Framework, "框架设置"),
            SettingsNavItem.Entry(ESettingsPage.AudioModule, "声音模块"),
            SettingsNavItem.Entry(ESettingsPage.AssetModule, "资源模块"),
            SettingsNavItem.Entry(ESettingsPage.UIModule, "UI 模块"),
            SettingsNavItem.Entry(ESettingsPage.Pool, "对象池模块"),
            SettingsNavItem.Entry(ESettingsPage.Save, "存档模块"),
            SettingsNavItem.Group("DEVELOPMENT"),
            SettingsNavItem.Entry(ESettingsPage.EditorConfig, "编辑器配置"),
            SettingsNavItem.Entry(ESettingsPage.Build, "打包发布"),
            SettingsNavItem.Entry(ESettingsPage.DefineSymbol, "Define Symbol")
        };

        private static readonly SettingsNavItem[] assetNavItems =
        {
            SettingsNavItem.Entry(ESettingsPage.AudioCatalog, "声音配置"),
            SettingsNavItem.Entry(ESettingsPage.UIViews, "界面配置")
        };

        [SerializeField] private ESettingsPage selectedPage = ESettingsPage.Framework;

        private readonly Dictionary<ESettingsPage, SettingsPage> pages = new Dictionary<ESettingsPage, SettingsPage>();
        private readonly RuntimeSettingsDraft runtime = new RuntimeSettingsDraft();
        private EditorConfigPage editorConfig;
        private AudioCatalogPage audioCatalog;
        private UIViewsPage uiViews;
        private string uiDirectory;
        private ListView navList;
        private ListView assetNavList;
        private VisualElement unsavedIndicator;
        private Button saveButton;
        private VisualElement playModeBar;
        private Label pageTitle;
        private Label pageSubtitle;
        private VisualElement headerActions;
        private VisualElement pageContainer;
        private Label locationLabel;
        private Button showInProjectButton;
        private UnityEngine.Object location;

        private ESettingsGroup Group => selectedPage.GetGroup();
        private bool IsReadOnly => EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying;
        private bool RuntimeAvailable => runtime.Paths.Length == 1 && runtime.Properties != null;
        private bool IsDirty => Group switch
        {
            ESettingsGroup.Runtime => runtime.IsDirty,
            ESettingsGroup.Editor => editorConfig.IsDirty,
            ESettingsGroup.AudioCatalog => audioCatalog.IsDirty,
            ESettingsGroup.UIViews => uiViews.IsDirty,
            _ => false
        };

        [MenuItem(EditorTools.MenuRoot + "框架配置")]
        private static void Open()
        {
            var window = GetWindow<SparkSettingsWindow>();
            window.titleContent = new GUIContent("Spark Settings");
        }

        [Shortcut("Spark/保存当前配置分组", typeof(SparkSettingsWindow), KeyCode.S, ShortcutModifiers.Action)]
        private static void SaveFromShortcut(ShortcutArguments args)
        {
            if (args.context is not SparkSettingsWindow window || window.saveButton == null || window.IsReadOnly
                || window.rootVisualElement.Q(className: "spark-delete-backdrop") != null)
                return;

            var focused = window.rootVisualElement.focusController.focusedElement as VisualElement;
            if (focused?.GetFirstAncestorOfType<IntegerField>()?.isDelayed == true
                || focused?.GetFirstAncestorOfType<TextField>()?.isDelayed == true)
                focused.Blur();

            if (window.IsDirty)
                window.SaveChanges();
        }

        private void OnEnable()
        {
            minSize = new Vector2(960f, 640f);
            EditorApplication.projectChanged += OnProjectChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable()
        {
            EditorApplication.projectChanged -= OnProjectChanged;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            runtime.Changed -= UpdateState;
            runtime.Dispose();
            if (editorConfig != null)
                editorConfig.Changed -= UpdateState;
            if (audioCatalog != null)
                audioCatalog.Changed -= OnAudioCatalogChanged;
            if (uiViews != null)
                uiViews.Changed -= OnUIViewsChanged;
        }

        private void CreateGUI()
        {
            var scriptPath = AssetDatabase.GetAssetPath(MonoScript.FromScriptableObject(this));
            uiDirectory = $"{Path.GetDirectoryName(scriptPath).Replace('\\', '/')}/UI";

            var root = rootVisualElement;
            root.Clear();
            root.AddToClassList("spark-settings");
            var stylesheet = AssetDatabase.LoadAssetAtPath<StyleSheet>($"{uiDirectory}/SparkSettings.uss");
            if (root.styleSheets.Contains(stylesheet) == false)
                root.styleSheets.Add(stylesheet);

            AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{uiDirectory}/SparkSettingsWindow.uxml").CloneTree(root);
            unsavedIndicator = root.Q("unsaved-indicator");
            root.Q<Label>("unsaved-label").text = "有未保存修改";
            saveButton = root.Q<Button>("save-button");
            playModeBar = root.Q("play-mode-bar");
            pageTitle = root.Q<Label>("page-title");
            pageSubtitle = root.Q<Label>("page-subtitle");
            headerActions = root.Q("header-actions");
            pageContainer = root.Q("page-container");
            locationLabel = root.Q<Label>("location-label");
            showInProjectButton = root.Q<Button>("show-in-project-button");
            saveButton.clicked += SaveChanges;
            showInProjectButton.clicked += () => EditorGUIUtility.PingObject(location);

            runtime.Refresh();
            runtime.Changed -= UpdateState;
            runtime.Changed += UpdateState;
            if (editorConfig == null)
            {
                editorConfig = new EditorConfigPage();
                editorConfig.Refresh();
                editorConfig.Changed += UpdateState;
            }

            if (audioCatalog == null)
            {
                audioCatalog = new AudioCatalogPage(() => NavigateTo(ESettingsPage.AudioModule));
                audioCatalog.Changed += OnAudioCatalogChanged;
            }

            audioCatalog.Refresh(GetSavedAudioCatalog());
            if (uiViews == null)
                uiViews = new UIViewsPage(root, () => NavigateTo(ESettingsPage.EditorConfig), GetSavedMaxPoolCount);

            var navRowTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{uiDirectory}/NavRow.uxml");
            navList = root.Q<ListView>("nav-list");
            assetNavList = root.Q<ListView>("asset-nav-list");
            ConfigureNavList(navList, navItems, navRowTree);
            ConfigureNavList(assetNavList, assetNavItems, navRowTree);
            uiViews.Changed -= OnUIViewsChanged;
            if (Group == ESettingsGroup.UIViews)
                uiViews.Refresh();
            uiViews.Changed += OnUIViewsChanged;
            UpdateNavSelection();
            ShowPage();
        }

        public override void SaveChanges()
        {
            if (TrySaveCurrent())
                base.SaveChanges();
        }

        public override void DiscardChanges()
        {
            if (Group == ESettingsGroup.Runtime)
            {
                InvalidateRuntimePages();
                runtime.Discard();
            }
            else if (Group == ESettingsGroup.Editor)
            {
                editorConfig.Discard();
            }
            else if (Group == ESettingsGroup.AudioCatalog)
            {
                audioCatalog.Discard(GetSavedAudioCatalog());
            }
            else if (Group == ESettingsGroup.UIViews)
            {
                uiViews.Discard();
            }

            ShowPage();
            base.DiscardChanges();
        }

        private void ConfigureNavList(ListView list, SettingsNavItem[] items, VisualTreeAsset rowTree)
        {
            list.itemsSource = items;
            list.makeItem = rowTree.Instantiate;
            list.bindItem = (row, index) => BindNavRow(row, items[index]);
            list.selectedIndicesChanged += _ =>
            {
                var selectedIndex = list.selectedIndex;
                var target = selectedIndex >= 0 ? items[selectedIndex].Page : null;
                UpdateNavSelection();
                if (target.HasValue)
                    NavigateTo(target.Value);
            };
        }

        private void NavigateTo(ESettingsPage target)
        {
            if (target == selectedPage || (target.GetGroup() != Group && ResolveChanges("切换配置分组") == false))
                return;

            if (runtime.Refresh())
                InvalidateRuntimePages();

            selectedPage = target;
            if (Group == ESettingsGroup.AudioCatalog)
                audioCatalog.Refresh(GetSavedAudioCatalog());
            if (Group == ESettingsGroup.UIViews)
                uiViews.Refresh();
            UpdateNavSelection();
            ShowPage();
        }

        private void BindNavRow(VisualElement row, SettingsNavItem item)
        {
            row.EnableInClassList("spark-nav__group", item.IsGroup);
            row.Q<Label>("nav-title").text = item.Title;
            row.Q<Image>("nav-icon").image = item.Page switch
            {
                ESettingsPage.AudioCatalog => EditorGUIUtility.ObjectContent(null, typeof(AudioClip)).image,
                ESettingsPage.UIViews => EditorGUIUtility.ObjectContent(null, typeof(Canvas)).image,
                _ => null
            };

            var status = (Text: string.Empty, Kind: ESettingsNavStatus.None);
            if (item.Page.HasValue)
            {
                var page = item.Page.Value;
                if (page.IsRuntime() && runtime.Paths.Length > 1)
                    status = ("冲突", ESettingsNavStatus.Error);
                else if (page.IsRuntime() && RuntimeAvailable == false)
                    status = ("未找到", ESettingsNavStatus.Warning);
                else if (page == ESettingsPage.AudioCatalog && audioCatalog.Source == null)
                    status = ("未配置", ESettingsNavStatus.Warning);
                else if (page == ESettingsPage.UIViews && UIPrefabAssets.GetDirectory() == null)
                    status = ("未配置", ESettingsNavStatus.Warning);
                else if (page is ESettingsPage.Build or ESettingsPage.DefineSymbol)
                    status = ("规划中", ESettingsNavStatus.Planned);
            }

            var dirty = item.Page == selectedPage && IsDirty;
            row.Q<Label>("nav-unsaved").style.display = dirty ? DisplayStyle.Flex : DisplayStyle.None;
            var statusLabel = row.Q<Label>("nav-status");
            statusLabel.text = status.Text;
            statusLabel.EnableInClassList("spark-status--error", status.Kind == ESettingsNavStatus.Error);
            statusLabel.EnableInClassList("spark-status--warning", status.Kind == ESettingsNavStatus.Warning);
            statusLabel.EnableInClassList("spark-status--muted", status.Kind == ESettingsNavStatus.Planned);
        }

        private void UpdateNavSelection()
        {
            SetSelection(navList, navItems);
            SetSelection(assetNavList, assetNavItems);

            void SetSelection(ListView list, SettingsNavItem[] items)
            {
                var index = Array.FindIndex(items, item => item.Page == selectedPage);
                list.SetSelectionWithoutNotify(index < 0 ? Array.Empty<int>() : new int[] { index });
            }
        }

        private void ShowPage()
        {
            if (pages.TryGetValue(selectedPage, out var page) == false)
            {
                page = CreatePage(selectedPage);
                pages.Add(selectedPage, page);
            }

            VisualElement view;
            var subtitle = page.Subtitle;
            if (Group == ESettingsGroup.Runtime && RuntimeAvailable == false)
            {
                if (runtime.Paths.Length > 1)
                {
                    view = ConfigStateViews.CreateConflictView(uiDirectory, RuntimeAssetName, runtime.Paths);
                    subtitle = $"{RuntimeAssetName} · 找到多份配置，不可编辑";
                }
                else
                {
                    view = ConfigStateViews.CreateMissingView(uiDirectory, RuntimeAssetName, CreateRuntimeAsset);
                    subtitle = $"{RuntimeAssetName} · 未找到配置";
                }
            }
            else
            {
                view = page.GetView(uiDirectory);
            }

            if (view.parent != pageContainer)
            {
                pageContainer.Clear();
                pageContainer.Add(view);
            }

            pageTitle.text = page.Title;
            pageSubtitle.text = subtitle;
            headerActions.Clear();
            page.BuildHeaderActions(headerActions);
            UpdateState();
        }

        private void UpdateState()
        {
            var dirty = IsDirty;
            hasUnsavedChanges = dirty;
            saveChangesMessage = $"{GroupName()}有未保存修改。";
            unsavedIndicator.style.display = dirty ? DisplayStyle.Flex : DisplayStyle.None;
            playModeBar.style.display = IsReadOnly ? DisplayStyle.Flex : DisplayStyle.None;
            saveButton.SetEnabled(dirty && IsReadOnly == false);
            pageContainer.Query(className: "spark-editable").ForEach(element => element.SetEnabled(IsReadOnly == false));
            audioCatalog.SetReadOnly(IsReadOnly);
            uiViews.SetReadOnly(IsReadOnly);
            if (pageContainer.Q<Button>("create-button") is Button create)
                create.SetEnabled(IsReadOnly == false && dirty == false);

            location = Group switch
            {
                ESettingsGroup.Runtime when RuntimeAvailable => runtime.Source,
                ESettingsGroup.Editor when editorConfig.AssetPath != null => AssetDatabase.LoadMainAssetAtPath(editorConfig.AssetPath),
                ESettingsGroup.AudioCatalog => audioCatalog.Source,
                ESettingsGroup.UIViews when uiViews.AssetPath != null => AssetDatabase.LoadMainAssetAtPath(uiViews.AssetPath),
                _ => null
            };
            locationLabel.text = location != null ? AssetDatabase.GetAssetPath(location) : "—";
            showInProjectButton.SetEnabled(location != null);
            navList.RefreshItems();
            assetNavList.RefreshItems();
        }

        private bool ResolveChanges(string action)
        {
            if (IsDirty == false)
                return true;

            var choice = EditorUtility.DisplayDialogComplex("未保存修改", $"{GroupName()}有未保存修改。{action}前要保存吗？", "保存", "取消", "放弃");
            if (choice == 0)
                return TrySaveCurrent();
            if (choice != 2)
                return false;

            DiscardChanges();
            return true;
        }

        private bool TrySaveCurrent()
        {
            if (IsDirty == false)
                return true;

            string error = null;
            bool saved;
            try
            {
                saved = Group switch
                {
                    ESettingsGroup.Runtime => runtime.TrySave(out error),
                    ESettingsGroup.Editor => editorConfig.TrySave(out error),
                    ESettingsGroup.AudioCatalog => audioCatalog.TrySave(GetSavedAudioCatalog(), out error),
                    ESettingsGroup.UIViews => uiViews.TrySave(GetSavedMaxPoolCount(), out error),
                    _ => throw new InvalidOperationException("分组不支持保存。")
                };
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                saved = false;
                error = "写入配置失败，请检查控制台。";
            }

            if (saved == false)
            {
                EditorUtility.DisplayDialog("保存失败", error, "确定");
                return false;
            }

            if (Group == ESettingsGroup.Runtime)
            {
                pages.Remove(ESettingsPage.Save);
                audioCatalog.Refresh(GetSavedAudioCatalog());
            }

            if (selectedPage == ESettingsPage.Save)
                ShowPage();
            else
                UpdateState();

            return true;
        }

        private void OnFocus()
        {
            if (pageContainer == null || selectedPage != ESettingsPage.AudioCatalog)
                return;

            if (runtime.Refresh())
                InvalidateRuntimePages();
            audioCatalog.Refresh(GetSavedAudioCatalog());
            OnAudioCatalogChanged();
        }

        private void OnProjectChanged()
        {
            if (pageContainer == null)
                return;

            if (runtime.Refresh())
                InvalidateRuntimePages();
            else
                pages.Remove(ESettingsPage.AudioModule);

            editorConfig.Refresh();
            audioCatalog.Refresh(GetSavedAudioCatalog());
            if (Group == ESettingsGroup.UIViews)
                uiViews.Refresh();
            ShowPage();
        }

        private void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (pageContainer == null)
                return;

            if (state == PlayModeStateChange.ExitingEditMode && ResolveChanges("进入 Play Mode") == false)
            {
                EditorApplication.isPlaying = false;
                return;
            }

            UpdateState();
        }

        private void InvalidateRuntimePages()
        {
            foreach (var item in navItems)
            {
                if (item.Page is ESettingsPage page && page.IsRuntime())
                    pages.Remove(page);
            }
        }

        private void CreateRuntimeAsset()
        {
            if (IsReadOnly || IsDirty)
                return;

            var path = EditorUtility.SaveFilePanelInProject("新建框架配置", RuntimeAssetName, "asset", "选择框架配置的保存位置。");
            if (string.IsNullOrEmpty(path))
                return;

            if (RuntimeSettingsDraft.FindPaths().Length > 0 || AssetDatabase.LoadMainAssetAtPath(path) != null || File.Exists(path))
            {
                EditorUtility.DisplayDialog("无法新建配置", "项目已有框架配置，或目标路径已被占用。", "确定");
                OnProjectChanged();
                return;
            }

            var settings = CreateInstance<FrameworkSettings>();
            try
            {
                AssetDatabase.CreateAsset(settings, path);
                if (EditorUtility.IsPersistent(settings) == false)
                    EditorUtility.DisplayDialog("创建失败", "无法创建框架配置。", "确定");
            }
            finally
            {
                if (EditorUtility.IsPersistent(settings) == false)
                    DestroyImmediate(settings);
            }

            OnProjectChanged();
        }

        private AudioCatalog GetSavedAudioCatalog()
        {
            if (runtime.Paths.Length != 1 || runtime.Source == null)
                return null;

            using var source = new SerializedObject(runtime.Source);
            var catalog = source.FindProperty("audio.catalog").objectReferenceValue as AudioCatalog;
            var path = catalog != null ? AssetDatabase.GetAssetPath(catalog) : null;
            return string.IsNullOrEmpty(path) == false && AssetDatabase.LoadAssetAtPath<AudioCatalog>(path) == catalog ? catalog : null;
        }

        private void OnAudioCatalogChanged()
        {
            if (Group == ESettingsGroup.AudioCatalog)
                pageSubtitle.text = audioCatalog.Subtitle;

            UpdateState();
        }

        private int? GetSavedMaxPoolCount()
        {
            return runtime.Paths.Length == 1 && runtime.Source != null ? runtime.Source.Pool.MaxCacheCount : null;
        }

        private void OnUIViewsChanged()
        {
            if (Group == ESettingsGroup.UIViews)
                pageSubtitle.text = uiViews.Subtitle;

            UpdateState();
        }

        private string GroupName()
        {
            return Group switch
            {
                ESettingsGroup.Runtime => "Runtime 分组",
                ESettingsGroup.AudioCatalog => "声音配置",
                ESettingsGroup.UIViews => "界面配置",
                _ => "编辑器配置"
            };
        }

        private SettingsPage CreatePage(ESettingsPage page)
        {
            return page switch
            {
                ESettingsPage.Framework => new FrameworkPage { Draft = runtime },
                ESettingsPage.AudioModule => new AudioModulePage { Draft = runtime },
                ESettingsPage.AssetModule => new AssetModulePage { Draft = runtime },
                ESettingsPage.UIModule => new UIModulePage { Draft = runtime },
                ESettingsPage.Pool => new PoolPage { Draft = runtime },
                ESettingsPage.Save => new SavePage { Draft = runtime },
                ESettingsPage.AudioCatalog => audioCatalog,
                ESettingsPage.UIViews => uiViews,
                ESettingsPage.EditorConfig => editorConfig,
                ESettingsPage.Build => new PlaceholderPage("打包发布", "规划中", null, "打包发布功能规划中，先预留位置。"),
                ESettingsPage.DefineSymbol => new PlaceholderPage("Define Symbol", "规划中", null, "按 平台 × 包类型（Debug / 内测 / 正式）预配置 Define Symbol，功能规划中。"),
                _ => throw new ArgumentOutOfRangeException(nameof(page), page, null)
            };
        }
    }
}
