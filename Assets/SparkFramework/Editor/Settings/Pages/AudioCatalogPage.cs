using System;
using System.Collections.Generic;
using System.Linq;
using Spark.Runtime.Audio;
using Spark.Runtime.ScriptableObject;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using ClipReference = Spark.Editor.Settings.AudioCatalogEntry.ClipReference;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// 声音目录页面：按分组浏览和编辑 AudioCatalog 中的声音条目。
    /// </summary>
    internal sealed class AudioCatalogPage : SettingsPage
    {
        private const int DefaultConcurrentSliderMax = 32;

        private static readonly EAudioGroup[] groups = (EAudioGroup[])Enum.GetValues(typeof(EAudioGroup));

        private readonly List<Entry<AudioCatalogEntry>> entries = new List<Entry<AudioCatalogEntry>>();
        private readonly Dictionary<string, AudioClip> resolvedClips = new Dictionary<string, AudioClip>(StringComparer.Ordinal);
        private readonly Action openAudioModule;
        private AudioCatalogEntry[] persistedEntries = Array.Empty<AudioCatalogEntry>();
        private string sourceState;
        private VisualElement missing;
        private VisualElement content;
        private bool isReadOnly;
        private readonly Dictionary<EAudioGroup, ToolbarToggle> groupTabs = new Dictionary<EAudioGroup, ToolbarToggle>();
        private readonly List<Entry<AudioCatalogEntry>> visibleEntries = new List<Entry<AudioCatalogEntry>>();
        private EAudioGroup currentGroup;
        private Entry<AudioCatalogEntry> current;

        private VisualTreeAsset errorNoteTree;
        private MultiColumnListView entryList;
        private ToolbarSearchField searchField;
        private VisualElement detail;
        private Label emptyDetail;
        private VisualElement entryActions;
        private VisualElement errorNotes;
        private TextField keyField;
        private ListView clipList;
        private ScrollView clipListScroll;
        private Toggle loopField;
        private Toggle cacheField;
        private SliderInt maxConcurrentSlider;
        private IntegerField maxConcurrentField;
        private Slider volumeField;
        private Toggle randomVolumeField;
        private VisualElement volumeRange;
        private Slider minVolumeField;
        private Slider maxVolumeField;
        private Slider pitchField;
        private Toggle randomPitchField;
        private VisualElement pitchRange;
        private Slider minPitchField;
        private Slider maxPitchField;
        private Toggle is3DField;
        private VisualElement spatialGroup;
        private Slider minDistanceField;
        private Slider maxDistanceField;
        private EnumField rolloffField;

        internal event Action Changed;

        public override string Title => "声音配置";
        public override string Subtitle => Source != null ? $"AudioCatalog · 共 {entries.Count} 条 · Key 全局唯一" : "未配置声音目录";
        public override string AssetPath => Source != null ? AssetDatabase.GetAssetPath(Source) : null;
        internal AudioCatalog Source { get; private set; }
        internal bool IsDirty => entries.Count != persistedEntries.Length || entries.Where((entry, index) => entry.Draft.Matches(persistedEntries[index]) == false).Any();

        internal AudioCatalogPage(Action openAudioModule)
        {
            this.openAudioModule = openAudioModule;
        }

        internal void Refresh(AudioCatalog source)
        {
            if (IsDirty == false)
            {
                var state = source != null ? EditorJsonUtility.ToJson(source) : null;
                if (source != Source || state != sourceState)
                {
                    Load(source, state);
                    return;
                }
            }

            SyncResourcesPaths();
            resolvedClips.Clear();
            clipList?.RefreshItems();
            entryList?.RefreshItems();
            if (errorNotes != null)
                RefreshErrors();
        }

        internal void Discard(AudioCatalog source)
        {
            Load(source, source != null ? EditorJsonUtility.ToJson(source) : null);
        }

        internal void SetReadOnly(bool readOnly)
        {
            if (isReadOnly == readOnly)
                return;

            isReadOnly = readOnly;
            if (clipList != null)
                UpdateClipEditability();
            entryList?.RefreshItems();
        }

        internal bool TrySave(AudioCatalog source, out string error)
        {
            if (source == null || source != Source || EditorJsonUtility.ToJson(source) != sourceState)
            {
                error = "声音目录已在面板外变更，请放弃草稿后重新加载。";
                return false;
            }

            var invalid = entries.Find(item => HasError(item.Draft));
            if (invalid != null)
            {
                SelectEntry(invalid);
                error = $"声音条目「{GetEntryName(invalid.Draft)}」配置有误，请查看条目详情。";
                return false;
            }

            if (AssetDatabase.IsOpenForEdit(source) == false)
            {
                error = "声音目录文件不可写。";
                return false;
            }

            var values = entries.Select(entry => entry.Draft with { Key = entry.Draft.Key.Trim() }).ToArray();
            var saved = false;
            try
            {
                WriteEntries(source, values);
                AssetDatabase.SaveAssetIfDirty(source);
                saved = EditorUtility.IsDirty(source) == false;
            }
            finally
            {
                if (saved == false)
                    WriteEntries(source, persistedEntries);
            }

            if (saved == false)
            {
                error = "写入声音目录失败。";
                return false;
            }

            sourceState = EditorJsonUtility.ToJson(source);
            persistedEntries = values;
            for (var index = 0; index < entries.Count; index++)
            {
                entries[index].Draft = values[index];
                entries[index].Saved = values[index];
            }

            RefreshList();
            error = null;
            return true;
        }

        private void Load(AudioCatalog source, string state)
        {
            Source = source;
            sourceState = state;
            resolvedClips.Clear();
            entries.Clear();
            current = null;
            persistedEntries = Array.Empty<AudioCatalogEntry>();
            if (source != null)
            {
                using var serialized = new SerializedObject(source);
                using var definitions = serialized.FindProperty("definitions");
                persistedEntries = new AudioCatalogEntry[definitions.arraySize];
                for (var index = 0; index < persistedEntries.Length; index++)
                {
                    var value = AudioCatalogEntry.Read(definitions.GetArrayElementAtIndex(index));
                    persistedEntries[index] = value;
                    entries.Add(new Entry<AudioCatalogEntry>(value));
                }

                SyncResourcesPaths();
            }

            if (content != null)
                RefreshView();
        }

        // 资源移动后按 GUID 刷新 Resources 路径并直接写回声音目录，不计入草稿修改
        private void SyncResourcesPaths()
        {
            if (Source == null || isReadOnly || AssetDatabase.IsOpenForEdit(Source) == false)
                return;

            var persisted = persistedEntries.Select(entry => entry.WithResourcesPaths()).ToArray();
            var persistedChanged = persisted.Where((entry, index) => ReferenceEquals(entry, persistedEntries[index]) == false).Any();
            var entryChanged = false;
            foreach (var entry in entries)
            {
                var saved = entry.Saved.WithResourcesPaths();
                var draft = ReferenceEquals(entry.Draft, entry.Saved) ? saved : entry.Draft.WithResourcesPaths();
                entryChanged |= ReferenceEquals(saved, entry.Saved) == false || ReferenceEquals(draft, entry.Draft) == false;
                entry.Saved = saved;
                entry.Draft = draft;
            }

            if (persistedChanged)
            {
                WriteEntries(Source, persisted);
                AssetDatabase.SaveAssetIfDirty(Source);
                sourceState = EditorJsonUtility.ToJson(Source);
                persistedEntries = persisted;
            }

            if (entryChanged && current != null && clipList != null)
                clipList.itemsSource = new List<ClipReference>(current.Draft.Clips);
        }

        private static void WriteEntries(AudioCatalog source, AudioCatalogEntry[] values)
        {
            using var serialized = new SerializedObject(source);
            using var definitions = serialized.FindProperty("definitions");
            definitions.arraySize = values.Length;
            for (var index = 0; index < values.Length; index++)
            {
                values[index].Write(definitions.GetArrayElementAtIndex(index));
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(source);
        }

        protected override void Build(VisualElement root, string uiDirectory)
        {
            missing = CreatePlaceholder(uiDirectory, "请在 RUNTIME 的声音模块中指定声音资源。", "打开声音模块", openAudioModule);
            root.Add(missing);

            content = LoadTemplate(uiDirectory, "AudioCatalogPage.uxml").Instantiate();
            content.RegisterCallback<AttachToPanelEvent>(OnPageOpened);
            content.AddToClassList("spark-page__view");
            root.Add(content);
            root = content;
            var add = root.Q<Button>("add-button");
            add.AddToClassList("spark-editable");
            add.clicked += AddEntry;
            root.Q("entry-actions").Query<Button>().ForEach(button => button.AddToClassList("spark-editable"));
            root.Q("audio-detail").Query<VisualElement>(className: "spark-field").ForEach(element => element.AddToClassList("spark-editable"));
            root.Q("audio-detail").Query<Toggle>().ForEach(element => element.AddToClassList("spark-editable"));
            errorNoteTree = LoadTemplate(uiDirectory, "ErrorNote.uxml");
            var clipRowTree = LoadTemplate(uiDirectory, "AudioClipRow.uxml");

            searchField = root.Q<ToolbarSearchField>("search-field");
            searchField.RegisterValueChangedCallback(_ => RefreshList());
            detail = root.Q("audio-detail");
            emptyDetail = root.Q<Label>("empty-detail");
            entryActions = root.Q("entry-actions");
            var saveButton = entryActions.Q<Button>("save-entry-button");
            entryActions.Q<Button>("cancel-entry-button").clicked += () =>
            {
                current.Draft = current.Saved;
                RefreshList();
                Changed?.Invoke();
            };
            saveButton.clicked += () =>
            {
                current.Saved = current.Draft;
                RefreshList();
            };

            errorNotes = root.Q("error-notes");
            keyField = root.Q<TextField>("key-field");
            clipList = root.Q<ListView>("clip-list");
            clipList.AddManipulator(new ContextualMenuManipulator(BuildClipMenu));
            clipListScroll = clipList.Q<ScrollView>();
            clipListScroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            clipListScroll.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => FitClipListViewport());
            clipList.makeItem = () =>
            {
                var row = new VisualElement();
                row.AddToClassList("spark-audio-clip");
                clipRowTree.CloneTree(row);
                var field = row.Q<ObjectField>();
                field.Q(className: "unity-object-field-display").Add(row.Q<Label>("clip-missing"));
                field.RegisterValueChangedCallback(evt =>
                {
                    var index = (int)field.userData;
                    var clip = (AudioClip)evt.newValue;
                    var guid = string.Empty;
                    if (clip != null && AssetReferenceEditorUtility.IsProjectAsset(clip) == false)
                    {
                        BindClipRow(row, index);
                        Debug.LogError($"[Spark.Editor]请选择 Assets 下非 Editor 目录中的声音片段：{AssetDatabase.GetAssetPath(clip)}");
                        return;
                    }

                    if (clip != null && (AssetDatabase.IsMainAsset(clip) == false
                        || AssetDatabase.TryGetGUIDAndLocalFileIdentifier(clip, out guid, out long _) == false || string.IsNullOrEmpty(guid)))
                    {
                        BindClipRow(row, index);
                        EditorUtility.DisplayDialog("无法使用片段", "请选择独立的 AudioClip 资源。", "确定");
                        return;
                    }

                    SetClip(index, guid, clip);
                });
                var package = row.Q<Button>("clip-package");
                package.clicked += () => ShowClipPackageMenu(package, (int)field.userData);
                return row;
            };
            clipList.bindItem = BindClipRow;
            clipList.unbindItem = (row, _) => row.Q<ObjectField>().userData = null;
            clipList.itemsSource = new List<ClipReference>();
            UpdateClipEditability();
            loopField = root.Q<Toggle>("loop-field");
            cacheField = root.Q<Toggle>("cache-field");
            volumeField = root.Q<Slider>("volume-field");
            randomVolumeField = root.Q<Toggle>("random-volume-field");
            volumeRange = root.Q("volume-range");
            minVolumeField = root.Q<Slider>("min-volume-field");
            maxVolumeField = root.Q<Slider>("max-volume-field");
            pitchField = root.Q<Slider>("pitch-field");
            randomPitchField = root.Q<Toggle>("random-pitch-field");
            pitchRange = root.Q("pitch-range");
            minPitchField = root.Q<Slider>("min-pitch-field");
            maxPitchField = root.Q<Slider>("max-pitch-field");
            is3DField = root.Q<Toggle>("is-3d-field");
            spatialGroup = root.Q("spatial-group");
            minDistanceField = root.Q<Slider>("min-distance-field");
            maxDistanceField = root.Q<Slider>("max-distance-field");
            rolloffField = root.Q<EnumField>("rolloff-field");
            rolloffField.Init(EAudioRolloffMode.Logarithmic);

            // 滑条默认给出常用区间，允许从数字框输入更大的并发数。
            maxConcurrentSlider = root.Q<SliderInt>("max-concurrent-slider");
            maxConcurrentField = new IntegerField { isDelayed = true, tooltip = "最大并发" };
            maxConcurrentField.AddToClassList("spark-audio-detail__concurrent-input");
            maxConcurrentField.AddToClassList("spark-editable");
            root.Q("max-concurrent-slot").Add(maxConcurrentField);
            maxConcurrentSlider.RegisterValueChangedCallback(evt => SetMaxConcurrent(evt.newValue));
            maxConcurrentField.RegisterValueChangedCallback(evt => SetMaxConcurrent(evt.newValue));

            BindDraft(keyField, (entry, value) => entry with { Key = value }, true);
            BindDraft(loopField, (entry, value) => entry with { Loop = value }, true);
            BindDraft(cacheField, (entry, value) => entry with { CacheClip = value }, true);
            BindDraft(volumeField, (entry, value) => entry with { Volume = value });
            BindDraft(randomVolumeField, (entry, value) => entry with { RandomVolume = value });
            BindDraft(minVolumeField, (entry, value) => entry with { MinVolume = value });
            BindDraft(maxVolumeField, (entry, value) => entry with { MaxVolume = value });
            BindDraft(pitchField, (entry, value) => entry with { Pitch = value });
            BindDraft(randomPitchField, (entry, value) => entry with { RandomPitch = value });
            BindDraft(minPitchField, (entry, value) => entry with { MinPitch = value });
            BindDraft(maxPitchField, (entry, value) => entry with { MaxPitch = value });
            BindDraft(is3DField, (entry, value) => entry with { Is3D = value });
            BindDraft(minDistanceField, (entry, value) => entry with { MinDistance = value });
            BindDraft(maxDistanceField, (entry, value) => entry with { MaxDistance = value });
            BindDraft(rolloffField, (entry, value) => entry with { RolloffMode = (EAudioRolloffMode)value });

            randomVolumeField.RegisterValueChangedCallback(evt => volumeRange.SetEnabled(evt.newValue));
            randomPitchField.RegisterValueChangedCallback(evt => pitchRange.SetEnabled(evt.newValue));
            is3DField.RegisterValueChangedCallback(evt => spatialGroup.SetEnabled(evt.newValue));

            BuildGroupTabs(root.Q("group-tabs"));

            entryList = root.Q<MultiColumnListView>("entry-list");
            entryList.columns.reorderable = false;
            entryList.columns.resizable = false;
            entryList.sortingEnabled = false;
            AddEntryColumn(entryList, visibleEntries, "name", "Name", 100f, GetEntryName, entry => HasError(entry) || entry.Clips.Any(clip => ResolveClip(clip.AssetGuid) == null));
            AddEntryColumn(entryList, visibleEntries, "loop", "Loop", 56f, entry => entry.Loop ? "On" : "Off");
            AddEntryColumn(entryList, visibleEntries, "cache", "Cache", 56f, entry => entry.CacheClip ? "On" : "Off");
            AddEntryColumn(entryList, visibleEntries, "concurrent", "Concurrency", 88f, entry => entry.MaxConcurrent.ToString());
            AddDeleteColumn(entryList, visibleEntries, DeleteEntry, () => isReadOnly == false);
            AddEntryCopyMenu<AudioCatalogEntry>(entryList, entry => entry.Key);
            entryList.itemsSource = visibleEntries;
            entryList.selectedIndicesChanged += _ => ShowEntry(entryList.selectedIndex < 0 ? null : visibleEntries[entryList.selectedIndex]);

            currentGroup = EAudioGroup.Sfx;
            RefreshView();
            clipList.viewController.itemsSourceSizeChanged += () =>
            {
                UpdateClipListSize();
                UpdateClips();
            };
            clipList.itemIndexChanged += (_, _) => UpdateClips();
        }

        private void OnPageOpened(AttachToPanelEvent evt)
        {
            for (var entryIndex = 0; entryIndex < entries.Count; entryIndex++)
            {
                var clips = entries[entryIndex].Draft.Clips;
                for (var clipIndex = 0; clipIndex < clips.Length; clipIndex++)
                {
                    var clip = clips[clipIndex];
                    if (string.IsNullOrEmpty(clip.AssetGuid))
                        continue;

                    var path = AssetDatabase.GUIDToAssetPath(clip.AssetGuid);
                    if (AssetReferenceEditorUtility.IsInEditorDirectory(path))
                        AssetReferenceEditorUtility.LogEditorReference($"Clips[{clipIndex}]", clip.AssetGuid, path);
                }
            }
        }

        private void RefreshView()
        {
            SetVisible(missing, Source == null);
            SetVisible(content, Source != null);
            SelectGroup(currentGroup);
        }

        private void UpdateClipEditability()
        {
            var editable = isReadOnly == false;
            clipList.reorderable = editable;
            clipList.Q(className: BaseListView.arraySizeFieldUssClassName).SetEnabled(editable);
            clipList.Q(className: BaseListView.footerUssClassName).Query<Button>().ForEach(button => button.SetEnabled(editable));
            clipList.RefreshItems();
        }

        private void BuildClipMenu(ContextualMenuPopulateEvent evt)
        {
            var row = evt.triggerEvent?.target as VisualElement;
            while (row != null && row != clipList && row.ClassListContains(BaseVerticalCollectionView.itemUssClassName) == false)
            {
                row = row.parent;
            }

            var clips = (List<ClipReference>)clipList.itemsSource;
            var entry = current;
            if (row == null || row == clipList || entry == null || row.Q<ObjectField>()?.userData is not int index || index >= clips.Count)
                return;

            if (clipList.selectedIndices.Contains(index) == false)
                clipList.SetSelection(index);

            var selected = clipList.selectedIndices.OrderBy(value => value).ToArray();
            var path = $"definitions.Array.data[{entries.IndexOf(entry)}].clips.Array.data[{index}]";
            var guid = clips[index].AssetGuid ?? string.Empty;
            evt.menu.MenuItems().Clear();
            evt.menu.AppendAction("Copy Property Path", _ => EditorGUIUtility.systemCopyBuffer = path);
            evt.menu.AppendSeparator();
            evt.menu.AppendAction("Copy", _ => EditorGUIUtility.systemCopyBuffer = guid);
            evt.menu.AppendAction("Paste", _ =>
            {
                if (CanEdit() == false)
                    return;

                var clip = GetPastedClip(out var pastedGuid);
                if (clip != null)
                    SetClip(index, pastedGuid, clip);
            }, action => CanEdit() && GetPastedClip(out _) != null ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled);
            evt.menu.AppendSeparator();
            evt.menu.AppendAction("Duplicate Array Element", _ =>
            {
                if (CanEdit() == false)
                    return;

                var copies = new int[selected.Length];
                for (var offset = 0; offset < selected.Length; offset++)
                {
                    var original = selected[offset] + offset;
                    copies[offset] = original + 1;
                    clips.Insert(copies[offset], clips[original]);
                }

                clipList.RefreshItems();
                UpdateClipListSize();
                UpdateClips();
                clipList.SetSelection(copies);
            }, EditStatus);
            evt.menu.AppendAction("Delete Array Element", _ =>
            {
                if (CanEdit() == false)
                    return;

                clipList.viewController.RemoveItems(new List<int>(selected));
                clipList.ClearSelection();
            }, EditStatus);
            evt.StopPropagation();

            bool CanEdit()
            {
                return isReadOnly == false && ReferenceEquals(current, entry) && ReferenceEquals(clipList.itemsSource, clips) && selected.All(value => value < clips.Count);
            }

            AudioClip GetPastedClip(out string pastedGuid)
            {
                pastedGuid = Guid.TryParseExact(EditorGUIUtility.systemCopyBuffer, "N", out var value) ? value.ToString("N") : string.Empty;
                var clip = ResolveClip(pastedGuid);
                return clip != null && AssetReferenceEditorUtility.IsProjectAsset(clip) ? clip : null;
            }

            DropdownMenuAction.Status EditStatus(DropdownMenuAction action)
            {
                return CanEdit() ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled;
            }
        }

        private void BindClipRow(VisualElement row, int index)
        {
            var field = row.Q<ObjectField>();
            field.userData = index;
            field.SetEnabled(isReadOnly == false);
            row.Q<Label>("element-label").text = $"Element {index}";
            var clips = (List<ClipReference>)clipList.itemsSource;
            var reference = clips[index];
            var clip = ResolveClip(reference.AssetGuid);
            var assetPath = clip != null ? AssetDatabase.GetAssetPath(clip)
                : string.IsNullOrEmpty(reference.AssetGuid) ? string.Empty : AssetDatabase.GUIDToAssetPath(reference.AssetGuid);
            var isInEditor = AssetReferenceEditorUtility.IsInEditorDirectory(assetPath);

            field.SetValueWithoutNotify(clip);
            var isMissing = clip == null && string.IsNullOrEmpty(reference.AssetGuid) == false;
            var missingLabel = field.Q<Label>("clip-missing");
            SetVisible(missingLabel.parent.Q<Label>(className: "unity-object-field-display__label"), isMissing == false);
            SetVisible(missingLabel, isMissing);
            field.tooltip = isInEditor ? $"引用的资源位于 Editor 目录：{assetPath}（GUID：{reference.AssetGuid}）"
                : isMissing ? $"Missing（{reference.AssetGuid}）"
                : string.IsNullOrEmpty(reference.ResourcesPath) ? assetPath : $"res://{reference.ResourcesPath}";

            var package = row.Q<Button>("clip-package");
            var (label, centered) = string.IsNullOrEmpty(reference.ResourcesPath)
                ? AssetReferenceEditorUtility.GetPackageLabel(reference.PackageName, false)
                : (AssetReferenceEditorUtility.ResourcesLabel, true);
            package.text = label;
            package.tooltip = $"资源包：{label}";
            package.EnableInClassList("spark-audio-clip__package--centered", centered);
            package.SetEnabled(isReadOnly == false);
        }

        private AudioClip ResolveClip(string guid)
        {
            if (string.IsNullOrEmpty(guid))
                return null;

            if (resolvedClips.TryGetValue(guid, out var clip) == false)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                clip = string.IsNullOrEmpty(path) || AssetReferenceEditorUtility.IsInEditorDirectory(path) ? null : AssetDatabase.LoadMainAssetAtPath(path) as AudioClip;
                resolvedClips.Add(guid, clip);
            }

            return clip;
        }

        private void SetClip(int index, string guid, AudioClip clip)
        {
            var clips = (List<ClipReference>)clipList.itemsSource;
            var resourcesPath = clip != null ? AssetReferenceEditorUtility.GetResourcesPath(AssetDatabase.GetAssetPath(clip)) : string.Empty;
            var packageName = string.IsNullOrEmpty(resourcesPath) ? clips[index].PackageName : string.Empty;
            clips[index] = new ClipReference(guid, packageName, resourcesPath);
            if (clip != null)
                resolvedClips[guid] = clip;
            UpdateClips();
            clipList.RefreshItem(index);
        }

        private void ShowClipPackageMenu(Button button, int index)
        {
            var clips = (List<ClipReference>)clipList.itemsSource;
            var reference = clips[index];
            if (string.IsNullOrEmpty(reference.ResourcesPath) == false)
            {
                AssetReferenceEditorUtility.ShowResourcesMenu(button.worldBound, true);
                return;
            }

            AssetReferenceEditorUtility.ShowPackageMenu(button.worldBound, reference.PackageName, false, packageName =>
            {
                if (isReadOnly || ReferenceEquals(clipList.itemsSource, clips) == false || index >= clips.Count || clips[index].Equals(reference) == false
                    || packageName == (reference.PackageName ?? string.Empty))
                    return;

                clips[index] = new ClipReference(reference.AssetGuid, packageName, reference.ResourcesPath);
                UpdateClips();
                clipList.RefreshItem(index);
            });
        }

        private void BindDraft<T>(BaseField<T> field, Func<AudioCatalogEntry, T, AudioCatalogEntry> change, bool refreshTable = false)
        {
            field.RegisterValueChangedCallback(evt =>
            {
                UpdateDraft(change.Invoke(current.Draft, evt.newValue));
                if (refreshTable)
                    entryList.RefreshItems();
                if (ReferenceEquals(field, keyField))
                {
                    RefreshErrors();
                    entryList.RefreshItems();
                }
            });
        }

        private void UpdateDraft(AudioCatalogEntry entry)
        {
            var wasDirty = current.IsDirty;
            current.Draft = entry;
            var isDirty = current.IsDirty;
            entryActions.SetEnabled(isDirty);
            if (wasDirty != isDirty)
                entryList.RefreshItems();
            Changed?.Invoke();
        }

        private void BuildGroupTabs(VisualElement tabBar)
        {
            foreach (var group in groups)
            {
                var tab = new ToolbarToggle();
                tab.AddToClassList("spark-tab");

                var content = tab.Q(className: Toggle.inputUssClassName);
                var title = new Label(GetGroupName(group));
                title.AddToClassList("spark-tab__title");
                content.Add(title);
                var count = new Label();
                count.AddToClassList("spark-tab__count");
                content.Add(count);
                tab.RegisterValueChangedCallback(evt => OnGroupTabChanged(group, evt.newValue));
                tabBar.Add(tab);
                groupTabs.Add(group, tab);
            }
        }

        private void OnGroupTabChanged(EAudioGroup group, bool isOn)
        {
            if (isOn)
                SelectGroup(group);
            else if (group == currentGroup)
                groupTabs[group].SetValueWithoutNotify(true);
        }

        private void SelectGroup(EAudioGroup group)
        {
            currentGroup = group;
            foreach (var (tabGroup, tab) in groupTabs)
            {
                tab.SetValueWithoutNotify(tabGroup == group);
            }

            RefreshList();
        }

        private void RefreshList(int fallbackIndex = 0)
        {
            var query = searchField.value.Trim();
            visibleEntries.Clear();
            visibleEntries.AddRange(entries.Where(entry => entry.Saved.Group == currentGroup
                && entry.Saved.Key.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0));

            var index = visibleEntries.IndexOf(current);
            if (index < 0 && visibleEntries.Count > 0)
                index = Math.Min(fallbackIndex, visibleEntries.Count - 1);

            entryList.RefreshItems();
            entryList.SetSelectionWithoutNotify(index < 0 ? Array.Empty<int>() : new int[] { index });
            ShowEntry(index < 0 ? null : visibleEntries[index]);
        }

        private void AddEntry()
        {
            var entry = new Entry<AudioCatalogEntry>(new AudioCatalogEntry { Group = currentGroup });
            entries.Add(entry);
            SelectEntry(entry);
            keyField.Focus();
            Changed?.Invoke();
        }

        private void SelectEntry(Entry<AudioCatalogEntry> entry)
        {
            current = entry;
            searchField.SetValueWithoutNotify(string.Empty);
            SelectGroup(entry.Draft.Group);
            if (entryList.selectedIndex >= 0)
                entryList.ScrollToItem(entryList.selectedIndex);
        }

        private void DeleteEntry(Entry<AudioCatalogEntry> entry)
        {
            if (isReadOnly)
                return;

            if (EditorUtility.DisplayDialog("删除声音", $"确定删除声音「{GetEntryName(entry.Draft)}」？", "删除", "取消") == false)
                return;

            var index = visibleEntries.IndexOf(entry);
            entries.Remove(entry);
            RefreshList(Math.Max(index, 0));
            Changed?.Invoke();
        }

        private bool HasDuplicateKey(AudioCatalogEntry entry)
        {
            var key = entry.Key.Trim();
            return entries.Count(item => item.Draft.Key.Trim() == key) > 1;
        }

        private bool HasError(AudioCatalogEntry entry)
        {
            return string.IsNullOrWhiteSpace(entry.Key) || HasInvalidClips(entry) || HasDuplicateKey(entry);
        }

        private static bool HasInvalidClips(AudioCatalogEntry entry)
        {
            return entry.Clips.Length == 0 || entry.Clips.Any(clip => string.IsNullOrEmpty(clip.AssetGuid));
        }

        private void RefreshErrors()
        {
            foreach (var (group, tab) in groupTabs)
            {
                var groupEntries = entries.Where(entry => entry.Draft.Group == group).ToArray();
                var hasError = groupEntries.Any(entry => HasError(entry.Draft));
                var countLabel = tab.Q<Label>(className: "spark-tab__count");
                countLabel.text = groupEntries.Length.ToString();
                countLabel.EnableInClassList("spark-status--error", hasError);
                tab.Q<Label>(className: "spark-tab__title").EnableInClassList("spark-status--error", hasError);
            }

            errorNotes.Clear();
            SetVisible(errorNotes, false);
            if (current == null)
                return;

            var entry = current.Draft;
            if (string.IsNullOrWhiteSpace(entry.Key))
                AddError("请输入声音 Key。");
            else if (HasDuplicateKey(entry))
                AddError($"Key 重复：{entry.Key}，Key 必须全局唯一。");
            else if (HasInvalidClips(entry))
                AddError("至少需要一个片段，请补全或移除空槽位。");

            for (var index = 0; index < entry.Clips.Length; index++)
            {
                var guid = entry.Clips[index].AssetGuid;
                if (string.IsNullOrEmpty(guid) == false && ResolveClip(guid) == null)
                    AddError($"片段 Element {index} 的引用已丢失。");
            }

            void AddError(string message)
            {
                var note = errorNoteTree.Instantiate();
                note.Q<Label>("note-text").text = message;
                errorNotes.Add(note);
                SetVisible(errorNotes, true);
            }
        }

        private void ShowEntry(Entry<AudioCatalogEntry> selection)
        {
            current = selection;
            SetVisible(detail, current != null);
            SetVisible(emptyDetail, current == null);
            entryActions.SetEnabled(current?.IsDirty == true);
            RefreshErrors();
            if (current == null)
            {
                clipList.itemsSource = new List<ClipReference>();
                return;
            }

            var entry = current.Draft;
            keyField.SetValueWithoutNotify(entry.Key);
            clipList.itemsSource = new List<ClipReference>(entry.Clips);
            clipList.ClearSelection();
            UpdateClipListSize();

            loopField.SetValueWithoutNotify(entry.Loop);
            cacheField.SetValueWithoutNotify(entry.CacheClip);
            ShowMaxConcurrent(entry.MaxConcurrent);

            volumeField.SetValueWithoutNotify(entry.Volume);
            randomVolumeField.SetValueWithoutNotify(entry.RandomVolume);
            minVolumeField.SetValueWithoutNotify(entry.MinVolume);
            maxVolumeField.SetValueWithoutNotify(entry.MaxVolume);
            volumeRange.SetEnabled(entry.RandomVolume);

            pitchField.SetValueWithoutNotify(entry.Pitch);
            randomPitchField.SetValueWithoutNotify(entry.RandomPitch);
            minPitchField.SetValueWithoutNotify(entry.MinPitch);
            maxPitchField.SetValueWithoutNotify(entry.MaxPitch);
            pitchRange.SetEnabled(entry.RandomPitch);

            is3DField.SetValueWithoutNotify(entry.Is3D);
            minDistanceField.SetValueWithoutNotify(entry.MinDistance);
            maxDistanceField.SetValueWithoutNotify(entry.MaxDistance);
            rolloffField.SetValueWithoutNotify(entry.RolloffMode);
            spatialGroup.SetEnabled(entry.Is3D);
        }

        private void UpdateClipListSize()
        {
            FitClipListViewport();
            // Unity 新增条目时会先滚到底部，列表展开后由外层详情负责滚动。
            clipListScroll.schedule.Execute(() => clipListScroll.scrollOffset = Vector2.zero);
        }

        private void FitClipListViewport()
        {
            var scrollHeight = clipListScroll.layout.height;
            var viewportHeight = clipListScroll.contentViewport.contentRect.height;
            // 滚动视图的边框和内边距不计入可见行高，布局后按实际差值补齐。
            var insets = viewportHeight > 0 && scrollHeight >= viewportHeight ? scrollHeight - viewportHeight : 0f;
            var rowsHeight = Math.Max(1, clipList.itemsSource.Count) * clipList.fixedItemHeight;
            var height = Mathf.Ceil(rowsHeight + insets);
            if (Mathf.Approximately(clipListScroll.style.height.value.value, height) == false)
                clipListScroll.style.height = height;
        }

        private void UpdateClips()
        {
            var clips = (List<ClipReference>)clipList.itemsSource;
            var saved = current.Saved.Clips;
            UpdateDraft(current.Draft with { Clips = clips.SequenceEqual(saved) ? saved : clips.ToArray() });
            RefreshErrors();
            entryList.RefreshItems();
        }

        private void SetMaxConcurrent(int value)
        {
            value = Math.Max(0, value);
            ShowMaxConcurrent(value);
            UpdateDraft(current.Draft with { MaxConcurrent = value });
            entryList.RefreshItems();
        }

        private void ShowMaxConcurrent(int value)
        {
            var maximum = Math.Max(DefaultConcurrentSliderMax, value);
            if (maximum > maxConcurrentSlider.highValue)
                maxConcurrentSlider.highValue = maximum;

            maxConcurrentSlider.SetValueWithoutNotify(value);
            maxConcurrentSlider.highValue = maximum;
            maxConcurrentField.SetValueWithoutNotify(value);
        }

        private static string GetEntryName(AudioCatalogEntry entry)
        {
            return string.IsNullOrWhiteSpace(entry.Key) ? "未命名" : entry.Key;
        }

        private static string GetGroupName(EAudioGroup group)
        {
            return group == EAudioGroup.Sfx ? "SFX" : group.ToString();
        }
    }
}
