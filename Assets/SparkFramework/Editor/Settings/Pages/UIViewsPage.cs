using System;
using System.Collections.Generic;
using System.Linq;
using Spark.Runtime.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// UI 界面页，按类型浏览界面并编辑选中预制体的层级与池化配置。
    /// </summary>
    internal sealed class UIViewsPage : SettingsPage
    {
        private static readonly string[] groups = { "全部", "Window", "Popup", "View" };
        private static readonly string[] layerNames = { "背景层", "窗口层", "弹窗层", "引导层", "提示层", "系统层" };

        private readonly VisualElement dialogHost;
        private readonly List<Entry<UIPrefabEntry>> views = new List<Entry<UIPrefabEntry>>();
        private readonly Dictionary<string, UIPrefabEntry> liveViews = new Dictionary<string, UIPrefabEntry>(StringComparer.Ordinal);
        private readonly Action configureDirectory;
        private readonly Func<int?> getMaxPoolCount;
        private bool readOnly;
        private string directory;
        private readonly List<Entry<UIPrefabEntry>> visibleViews = new List<Entry<UIPrefabEntry>>();
        private readonly List<ToolbarToggle> tabs = new List<ToolbarToggle>();
        private int groupIndex;

        private ToolbarSearchField searchField;
        private MultiColumnListView table;
        private VisualElement detail;
        private Label emptyDetail;
        private VisualElement issueNote;
        private Label issueLabel;
        private Label nameLabel;
        private Label classLabel;
        private Button prefabReference;
        private Button scriptReference;
        private Button openPrefab;
        private Button openScript;
        private VisualElement directoryNote;
        private VisualElement content;
        private VisualElement prefabSettings;
        private DropdownField layerField;
        private IntegerField orderField;
        private Toggle poolField;
        private VisualElement poolGroup;
        private SliderInt preloadField;
        private SliderInt maxCountField;
        private SliderInt minKeepField;
        private SliderInt minKeepPercentField;
        private Toggle autoCleanupField;
        private Toggle autoReleaseField;
        private Label safeAreaLabel;
        private Label animationLabel;
        private Label maskLabel;
        private VisualElement entryActions;
        private Entry<UIPrefabEntry> current;

        public UIViewsPage(VisualElement dialogHost, Action configureDirectory, Func<int?> getMaxPoolCount)
        {
            this.dialogHost = dialogHost;
            this.configureDirectory = configureDirectory;
            this.getMaxPoolCount = getMaxPoolCount;
        }

        public event Action Changed;

        public override string Title => "界面配置";
        public override string Subtitle => AssetPath == null ? "未配置有效的 UI 预制体目录" : $"{AssetPath}（含子目录）· {liveViews.Count} 个预制体";
        public override string AssetPath => directory;
        public bool IsDirty => views.Any(entry => entry.IsDirty);

        public void SetReadOnly(bool value)
        {
            if (readOnly == value)
                return;

            readOnly = value;
            table?.RefreshItems();
        }

        public override void BuildHeaderActions(VisualElement container)
        {
            if (directory == null)
                return;

            var rescanButton = new Button(Refresh) { text = "重新扫描" };
            rescanButton.AddToClassList("spark-page__action");
            container.Add(rescanButton);
        }

        public void Discard()
        {
            views.RemoveAll(entry => entry.IsDirty);
            Refresh();
        }

        public void Refresh()
        {
            directory = UIPrefabAssets.GetDirectory();
            liveViews.Clear();
            if (directory != null)
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { directory }))
                {
                    var entry = UIPrefabAssets.Read(guid, directory);
                    if (entry != null)
                        liveViews[guid] = entry;
                }
            }

            var existing = views.ToDictionary(entry => entry.Saved.Guid);
            views.RemoveAll(entry => entry.IsDirty == false && liveViews.ContainsKey(entry.Saved.Guid) == false);
            foreach (var entry in liveViews.Values)
            {
                if (existing.TryGetValue(entry.Guid, out var previous) == false)
                    views.Add(new Entry<UIPrefabEntry>(entry));
                else if (previous.IsDirty == false)
                    previous.Saved = previous.Draft = entry;
            }

            views.Sort((left, right) => StringComparer.OrdinalIgnoreCase.Compare(left.Saved.Path, right.Saved.Path));
            if (table != null)
            {
                RefreshTabs();
                RefreshList();
            }
            Changed?.Invoke();
        }

        public bool TrySave(int? maxPoolCount, out string error)
        {
            return TrySave(views.Where(entry => entry.IsDirty).ToArray(), maxPoolCount, out error);
        }

        private bool TrySave(Entry<UIPrefabEntry>[] entries, int? maxPoolCount, out string error)
        {
            var savedDirectory = UIPrefabAssets.GetDirectory();
            var pending = new List<(Entry<UIPrefabEntry> Entry, UIPrefabEntry Actual)>();
            foreach (var entry in entries)
            {
                var issue = UIPrefabAssets.Validate(entry.Saved, entry.Draft, savedDirectory, maxPoolCount, out var actual);
                if (issue != null)
                {
                    error = $"「{actual?.Path ?? entry.Saved.Path}」\n{issue}";
                    Refresh();
                    SelectEntry(entry);
                    return false;
                }
                pending.Add((entry, actual));
            }

            // 先写依赖，再将用户实际修改的字段应用到变体的新继承值。
            var pendingPaths = new HashSet<string>(pending.Select(item => item.Actual.Path), StringComparer.Ordinal);
            var dependencies = new Dictionary<string, string[]>(StringComparer.Ordinal);
            if (pending.Count > 1)
            {
                foreach (var path in pendingPaths)
                    dependencies.Add(path, AssetDatabase.GetDependencies(path).Where(dependency => dependency != path && pendingPaths.Contains(dependency)).ToArray());
            }
            var writtenPaths = new HashSet<string>(StringComparer.Ordinal);
            var ordered = pending.Count > 1
                ? pending.OrderBy(item => dependencies[item.Actual.Path].Length)
                : pending.AsEnumerable();
            foreach (var (entry, original) in ordered)
            {
                var actual = pending.Count > 1 ? UIPrefabAssets.Read(original.Guid, savedDirectory) : original;
                var issue = actual == null || actual.Path != original.Path || actual.Script != original.Script
                            || actual.ViewId != original.ViewId || actual.Ambiguous
                    ? "保存期间预制体目标已变更。"
                    : UIPrefabAssets.TryWrite(actual, UIPrefabAssets.ApplyDraft(actual, entry.Saved, entry.Draft), maxPoolCount);
                if (issue != null)
                {
                    // 只重设受本次成功写入影响的继承基线，保留待提交的字段。
                    foreach (var (waiting, before) in pending)
                    {
                        if (waiting.IsDirty == false || writtenPaths.Count == 0 || dependencies[before.Path].Any(writtenPaths.Contains) == false)
                            continue;
                        var after = UIPrefabAssets.Read(before.Guid, savedDirectory);
                        if (after == null || after.Path != before.Path || after.Script != before.Script || after.ViewId != before.ViewId || after.Ambiguous)
                            continue;

                        waiting.Draft = UIPrefabAssets.ApplyDraft(after, waiting.Saved, waiting.Draft);
                        waiting.Saved = after;
                    }

                    error = $"「{original.Path}」\n{issue}";
                    Refresh();
                    SelectEntry(entry);
                    return false;
                }

                entry.Saved = entry.Draft;
                writtenPaths.Add(original.Path);
            }

            Refresh();
            error = null;
            return true;
        }

        private void SelectEntry(Entry<UIPrefabEntry> entry)
        {
            current = entry;
            tabs[groupIndex].SetValueWithoutNotify(false);
            groupIndex = 0;
            tabs[0].SetValueWithoutNotify(true);
            searchField.SetValueWithoutNotify(string.Empty);
            RefreshList();
        }

        protected override void Build(VisualElement root, string uiDirectory)
        {
            directoryNote = CreatePlaceholder(uiDirectory, "请在编辑器配置中指定 UI 预制体目录。", "打开编辑器配置", configureDirectory);
            root.Add(directoryNote);

            content = LoadTemplate(uiDirectory, "UIViewsPage.uxml").Instantiate();
            content.AddToClassList("spark-page__view");
            root.Add(content);
            root = content;
            searchField = root.Q<ToolbarSearchField>("search-field");
            searchField.SetValueWithoutNotify(string.Empty);
            searchField.RegisterValueChangedCallback(_ => RefreshList());
            BuildTabs(root.Q<UnityEditor.UIElements.Toolbar>("view-tabs"));

            entryActions = root.Q("entry-actions");
            entryActions.Q<Button>("cancel-entry-button").clicked += () =>
            {
                current.Draft = current.Saved;
                Refresh();
            };
            entryActions.Q<Button>("save-entry-button").clicked += () =>
            {
                if (TrySave(new[] { current }, getMaxPoolCount.Invoke(), out var error) == false)
                    EditorUtility.DisplayDialog("保存失败", error, "确定");
            };
            entryActions.AddToClassList("spark-editable");

            detail = root.Q("view-detail");
            emptyDetail = root.Q<Label>("empty-detail");
            issueNote = root.Q("view-issue");
            LoadTemplate(uiDirectory, "ErrorNote.uxml").CloneTree(issueNote);
            issueLabel = issueNote.Q<Label>("note-text");
            nameLabel = root.Q<Label>("view-name");
            classLabel = root.Q<Label>("view-class");
            SetIcon(root.Q("prefab-icon"), "Prefab Icon");
            SetIcon(root.Q("script-icon"), "cs Script Icon");
            prefabSettings = root.Q("prefab-settings");
            prefabSettings.AddToClassList("spark-editable");
            prefabReference = root.Q<Button>("prefab-reference");
            prefabReference.clicked += () => PingReference(prefabReference);
            scriptReference = root.Q<Button>("script-reference");
            scriptReference.clicked += () => PingReference(scriptReference);
            openPrefab = root.Q<Button>("open-prefab-button");
            openPrefab.clicked += () => AssetDatabase.OpenAsset(AssetDatabase.LoadMainAssetAtPath(liveViews[current.Saved.Guid].Path));
            openScript = root.Q<Button>("open-script-button");
            openScript.clicked += () => AssetDatabase.OpenAsset(liveViews[current.Saved.Guid].Script);
            var add = root.Q<Button>("add-button");
            add.tooltip = "新增界面功能待实现";
            add.SetEnabled(false);

            layerField = root.Q<DropdownField>("layer-field");
            layerField.choices = layerNames.Select((name, index) => $"Layer{index + 1} · {name}").ToList();
            orderField = new IntegerField("Order") { isDelayed = true };
            orderField.AddToClassList("spark-field");
            root.Q("order-slot").Add(orderField);
            layerField.RegisterValueChangedCallback(evt =>
            {
                UpdateDraft(current.Draft with { Layer = (EUILayer)layerField.choices.IndexOf(evt.newValue) });
                RefreshList();
            });
            orderField.RegisterValueChangedCallback(evt =>
            {
                UpdateDraft(current.Draft with { Order = evt.newValue });
                RefreshList();
            });

            safeAreaLabel = root.Q<Label>("safe-area-state");
            animationLabel = root.Q<Label>("animation-state");
            maskLabel = root.Q<Label>("mask-state");

            poolField = root.Q<Toggle>("pool-field");
            poolGroup = root.Q("pool-group");
            preloadField = root.Q<SliderInt>("preload-field");
            maxCountField = root.Q<SliderInt>("max-count-field");
            minKeepField = root.Q<SliderInt>("min-keep-field");
            minKeepPercentField = root.Q<SliderInt>("min-keep-percent-field");
            autoCleanupField = root.Q<Toggle>("auto-cleanup-field");
            autoReleaseField = root.Q<Toggle>("auto-release-field");
            poolField.RegisterValueChangedCallback(evt =>
            {
                var updated = evt.newValue == false && current.Saved.HasPool == false
                    ? current.Saved with { Layer = current.Draft.Layer, Order = current.Draft.Order }
                    : current.Draft with { Pooled = evt.newValue };
                UpdateDraft(updated);
                if (evt.newValue == false && current.Saved.HasPool == false)
                    ShowView(current);
                poolGroup.SetEnabled(evt.newValue);
            });
            preloadField.RegisterValueChangedCallback(evt => UpdateDraft(current.Draft with { PreloadCount = evt.newValue }));
            maxCountField.RegisterValueChangedCallback(evt => UpdateDraft(current.Draft with { MaxCount = evt.newValue }));
            minKeepField.RegisterValueChangedCallback(evt => UpdateDraft(current.Draft with { MinKeepCount = evt.newValue }));
            minKeepPercentField.RegisterValueChangedCallback(evt => UpdateDraft(current.Draft with { MinKeepPercent = evt.newValue }));
            autoCleanupField.RegisterValueChangedCallback(evt => UpdateDraft(current.Draft with { AutoCleanup = evt.newValue }));
            autoReleaseField.RegisterValueChangedCallback(evt => UpdateDraft(current.Draft with { AutoRelease = evt.newValue }));

            table = root.Q<MultiColumnListView>("view-table");
            table.columns.reorderable = false;
            table.columns.resizable = false;
            table.sortingEnabled = true;
            AddEntryColumn(table, visibleViews, "name", "Name", 100f, view => view.Name, view => liveViews.TryGetValue(view.Guid, out var live) == false || live.Issue.Length > 0);
            AddEntryColumn(table, visibleViews, "type", "Type", 64f, view => view.Kind);
            AddEntryColumn(table, visibleViews, "layer", "Layer", 64f, view => liveViews.TryGetValue(view.Guid, out var live) && live.Ambiguous == false ? view.Layer.ToString() : "—");
            AddEntryColumn(table, visibleViews, "order", "Order", 68f, view => liveViews.TryGetValue(view.Guid, out var live) && live.Ambiguous == false ? view.Order.ToString() : "—");
            AddDeleteColumn(table, visibleViews, ConfirmDelete, () => readOnly == false);
            AddEntryCopyMenu<UIPrefabEntry>(table, view => view.Name);
            table.itemsSource = visibleViews;
            table.columnSortingChanged += () => RefreshList();
            table.selectedIndicesChanged += _ => ShowView(table.selectedIndex < 0 ? null : visibleViews[table.selectedIndex]);

            RefreshTabs();
            RefreshList();
        }

        private void UpdateDraft(UIPrefabEntry view)
        {
            var wasDirty = current.IsDirty;
            current.Draft = view;
            RefreshActionState();
            if (wasDirty != current.IsDirty)
            {
                table.RefreshItems();
                Changed?.Invoke();
            }
        }

        private void RefreshActionState()
        {
            // 最外层由窗口控制 Play Mode；这里单独控制两个操作是否有目标。
            entryActions.Q<Button>("cancel-entry-button").SetEnabled(current?.IsDirty == true);
            entryActions.Q<Button>("save-entry-button").SetEnabled(current?.IsDirty == true
                && liveViews.TryGetValue(current.Saved.Guid, out var live) && live.Ambiguous == false);
        }

        private void ConfirmDelete(Entry<UIPrefabEntry> entry)
        {
            if (readOnly || liveViews.TryGetValue(entry.Saved.Guid, out var target) == false)
                return;

            var scriptPath = target.Script != null ? AssetDatabase.GetAssetPath(target.Script) : string.Empty;
            var canDeleteScript = scriptPath.StartsWith("Assets/", StringComparison.Ordinal)
                && scriptPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase);
            DeleteViewDialog.Open(dialogHost, target.Path, canDeleteScript, deleteScript =>
            {
                var actual = UIPrefabAssets.Read(target.Guid, UIPrefabAssets.GetDirectory());
                if (readOnly || actual?.Path != target.Path || (deleteScript && (actual.Script == null || AssetDatabase.GetAssetPath(actual.Script) != scriptPath)))
                {
                    EditorUtility.DisplayDialog("删除失败", "预制体或挂载脚本已变化，请重新扫描。", "确定");
                    Refresh();
                    return;
                }

                if (deleteScript)
                {
                    var references = AssetDatabase.FindAssets("t:Prefab").Union(AssetDatabase.FindAssets("t:Scene"))
                        .Select(AssetDatabase.GUIDToAssetPath)
                        .Where(path => path != actual.Path && (path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)
                            || path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)))
                        .Where(path => AssetDatabase.GetDependencies(path).Contains(scriptPath))
                        .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                        .ToArray();

                    if (references.Length > 0)
                    {
                        var paths = string.Join("\n", references.Take(8));
                        var more = references.Length > 8 ? $"\n另有 {references.Length - 8} 项。" : string.Empty;
                        if (EditorUtility.DisplayDialog("挂载脚本仍有引用",
                            $"删除「{scriptPath}」会影响以下预制体或场景。\n\n{paths}{more}\n\n确定继续删除吗？", "继续删除", "取消") == false)
                            return;
                    }
                }

                if (TryMoveToTrash(actual.Path) == false)
                {
                    EditorUtility.DisplayDialog("删除失败", $"无法将预制体移到回收站。\n{actual.Path}", "确定");
                    return;
                }

                views.Remove(entry);
                var scriptDeleted = deleteScript == false || TryMoveToTrash(scriptPath);
                Refresh();
                if (scriptDeleted == false)
                    EditorUtility.DisplayDialog("部分删除失败", $"预制体已移到回收站，脚本删除失败。\n{scriptPath}", "确定");
            });
        }

        private static bool TryMoveToTrash(string path)
        {
            try
            {
                return AssetDatabase.MoveAssetToTrash(path);
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogException(exception);
                return false;
            }
        }

        private void BuildTabs(UnityEditor.UIElements.Toolbar tabBar)
        {
            for (var index = 0; index < groups.Length; index++)
            {
                var tabIndex = index;
                var group = groups[index];
                var tab = new ToolbarToggle { value = index == groupIndex };
                tab.AddToClassList("spark-tab");
                var input = tab.Q(className: Toggle.inputUssClassName);
                var title = new Label(group);
                title.AddToClassList("spark-tab__title");
                input.Add(title);
                var countLabel = new Label();
                countLabel.AddToClassList("spark-tab__count");
                input.Add(countLabel);
                tab.RegisterValueChangedCallback(evt =>
                {
                    if (evt.newValue == false)
                    {
                        tab.SetValueWithoutNotify(groupIndex == tabIndex);
                        return;
                    }

                    tabs[groupIndex].SetValueWithoutNotify(false);
                    groupIndex = tabIndex;
                    RefreshList();
                });
                tabBar.Add(tab);
                tabs.Add(tab);
            }
        }

        private void RefreshTabs()
        {
            for (var index = 0; index < groups.Length; index++)
            {
                var group = groups[index];
                var groupViews = views.Where(view => index == 0 || view.Saved.Kind == group).ToArray();
                var hasIssue = groupViews.Any(view => liveViews.TryGetValue(view.Saved.Guid, out var live) == false || live.Issue.Length > 0);
                var tab = tabs[index];
                var countLabel = tab.Q<Label>(className: "spark-tab__count");
                countLabel.text = groupViews.Length.ToString();
                countLabel.EnableInClassList("spark-status--error", hasIssue);
                tab.Q<Label>(className: "spark-tab__title").EnableInClassList("spark-status--error", hasIssue);
            }
        }

        private void RefreshList(int fallbackIndex = 0)
        {
            var query = searchField.value.Trim();
            visibleViews.Clear();
            foreach (var entry in views)
            {
                var view = liveViews.TryGetValue(entry.Saved.Guid, out var live) ? live : entry.Saved;
                if (groupIndex != 0 && view.Kind != groups[groupIndex])
                    continue;
                if (view.Path.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 || view.ClassName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    visibleViews.Add(entry);
            }

            var sorting = table.sortedColumns.ToArray();
            if (sorting.Length > 0)
                visibleViews.Sort((left, right) => CompareViews(left.Draft, right.Draft, sorting));

            var selectedIndex = visibleViews.IndexOf(current);
            if (selectedIndex < 0 && visibleViews.Count > 0)
                selectedIndex = Math.Min(fallbackIndex, visibleViews.Count - 1);

            table.RefreshItems();
            table.SetSelectionWithoutNotify(selectedIndex < 0 ? Array.Empty<int>() : new int[] { selectedIndex });
            ShowView(selectedIndex < 0 ? null : visibleViews[selectedIndex]);
        }

        private static int CompareViews(UIPrefabEntry left, UIPrefabEntry right, SortColumnDescription[] sorting)
        {
            foreach (var sort in sorting)
            {
                var result = sort.columnName switch
                {
                    "type" => StringComparer.OrdinalIgnoreCase.Compare(left.Kind, right.Kind),
                    "layer" => left.Layer.CompareTo(right.Layer),
                    "order" => left.Order.CompareTo(right.Order),
                    _ => StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name)
                };
                if (result != 0)
                    return sort.direction == SortDirection.Ascending ? result : -result;
            }

            return StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name);
        }

        private static void PingReference(Button reference)
        {
            if (reference.userData is UnityEngine.Object asset && asset != null)
                EditorGUIUtility.PingObject(asset);
        }

        private void ShowView(Entry<UIPrefabEntry> selection)
        {
            current = selection;
            var live = current != null && liveViews.TryGetValue(current.Saved.Guid, out var actual) ? actual : null;
            SetVisible(directoryNote, directory == null);
            SetVisible(content, directory != null);
            SetVisible(detail, current != null);
            SetVisible(emptyDetail, current == null && directory != null);
            RefreshActionState();
            if (current == null)
                return;

            var view = current.Draft;
            var prefab = live != null ? AssetDatabase.LoadMainAssetAtPath(live.Path) : null;
            var script = live?.Script;
            nameLabel.text = prefab != null ? live.Path : "Missing";
            if (directory != null && nameLabel.text.StartsWith(directory + "/", StringComparison.Ordinal))
                nameLabel.text = nameLabel.text.Substring(directory.Length + 1);
            prefabReference.tooltip = live?.Path ?? view.Path;
            classLabel.text = script != null ? live.ClassName : "Missing";
            scriptReference.tooltip = live?.ClassName ?? view.ClassName;
            prefabReference.userData = prefab;
            scriptReference.userData = script;
            prefabReference.SetEnabled(prefab != null);
            scriptReference.SetEnabled(script != null);
            issueLabel.text = live?.Issue ?? "预制体已失效或离开扫描目录。可以取消此条草稿。";
            SetVisible(issueNote, issueLabel.text.Length > 0);
            openPrefab.SetEnabled(prefab != null);
            openScript.SetEnabled(script != null);
            SetVisible(prefabSettings, live != null && live.Ambiguous == false);
            if (live == null || live.Ambiguous)
                return;

            layerField.SetValueWithoutNotify(layerField.choices.ElementAtOrDefault((int)view.Layer));

            orderField.SetValueWithoutNotify(view.Order);
            poolField.SetValueWithoutNotify(view.Pooled);
            poolGroup.SetEnabled(view.Pooled);
            preloadField.SetValueWithoutNotify(view.PreloadCount);
            maxCountField.SetValueWithoutNotify(view.MaxCount);
            minKeepField.SetValueWithoutNotify(view.MinKeepCount);
            minKeepPercentField.SetValueWithoutNotify(view.MinKeepPercent);
            autoCleanupField.SetValueWithoutNotify(view.AutoCleanup);
            autoReleaseField.SetValueWithoutNotify(view.AutoRelease);

            ShowState(safeAreaLabel, live.SafeArea);
            ShowState(animationLabel, live.Animation);
            ShowState(maskLabel, live.Mask);
        }

        private static void ShowState(Label label, EUIComponentState state)
        {
            label.text = state switch
            {
                EUIComponentState.Off => "关",
                EUIComponentState.Valid => "有效",
                EUIComponentState.MissingComponent => "组件缺失",
                EUIComponentState.Missing => "目标缺失",
                EUIComponentState.MissingAnimation => "未配置片段",
                _ => "—"
            };
            label.EnableInClassList("spark-state--off", state == EUIComponentState.Off);
            label.EnableInClassList("spark-state--valid", state == EUIComponentState.Valid);
            label.EnableInClassList("spark-state--missing", state is EUIComponentState.Missing or EUIComponentState.MissingComponent or EUIComponentState.MissingAnimation);
            label.EnableInClassList("spark-state--na", state == EUIComponentState.NotApplicable);
        }
    }
}
