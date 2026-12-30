using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// 配置面板右侧页面的基类，提供页头信息并按需创建页面视图。
    /// </summary>
    internal abstract class SettingsPage
    {
        /// <summary>
        /// 在窗口会话内保存单条记录的已提交数据和草稿。
        /// </summary>
        protected sealed class Entry<T> where T : class
        {
            public Entry(T value)
            {
                Saved = value;
                Draft = value;
            }

            public T Saved { get; set; }
            public T Draft { get; set; }
            public bool IsDirty => EqualityComparer<T>.Default.Equals(Saved, Draft) == false;
        }

        private VisualElement view;

        public event Action SubtitleChanged;

        public abstract string Title { get; }
        public virtual string Subtitle => string.Empty;
        public virtual string AssetPath => null;

        public VisualElement GetView(string uiDirectory)
        {
            if (view != null)
                return view;

            view = new VisualElement();
            view.AddToClassList("spark-page__view");
            Build(view, uiDirectory);
            return view;
        }

        public virtual void BuildHeaderActions(VisualElement container)
        {
        }

        protected void NotifySubtitleChanged()
        {
            SubtitleChanged?.Invoke();
        }

        protected static void AddEntryColumn<T>(MultiColumnListView table, IList<Entry<T>> entries, string name, string title, float width,
            Func<T, string> getText, Func<T, bool> hasError = null) where T : class
        {
            table.columns.Add(new Column
            {
                name = name,
                title = title,
                sortable = table.sortingEnabled,
                optional = false,
                stretchable = name == "name",
                width = width,
                minWidth = width,
                makeHeader = name == "name" ? null : () =>
                {
                    var header = new Label(title);
                    header.AddToClassList("spark-table__centered");
                    return header;
                },
                makeCell = () =>
                {
                    var cell = new Label { pickingMode = PickingMode.Position };
                    cell.AddToClassList("spark-table__cell");
                    cell.EnableInClassList("spark-table__centered", name != "name");
                    return cell;
                },
                bindCell = (element, index) =>
                {
                    var entry = entries[index];
                    var cell = (Label)element;
                    cell.userData = entry;
                    var text = getText.Invoke(entry.Draft);
                    cell.text = name == "name" && entry.IsDirty ? $"* {text}" : text;
                    cell.EnableInClassList("spark-table__cell--error", hasError?.Invoke(entry.Draft) == true);
                },
                unbindCell = (element, _) => element.userData = null
            });
        }

        protected static void AddDeleteColumn<T>(MultiColumnListView table, IList<Entry<T>> entries, Action<Entry<T>> delete, Func<bool> canDelete) where T : class
        {
            const float width = 24f;
            var icon = EditorGUIUtility.IconContent("TreeEditor.Trash").image;
            table.columns.Add(new Column
            {
                name = "delete",
                title = string.Empty,
                sortable = false,
                optional = false,
                resizable = false,
                stretchable = false,
                width = width,
                minWidth = width,
                maxWidth = width,
                makeHeader = () => new VisualElement(),
                makeCell = () =>
                {
                    var button = new Button { tooltip = "删除" };
                    button.AddToClassList("spark-table__delete");
                    var image = new Image { image = icon, pickingMode = PickingMode.Ignore };
                    image.AddToClassList("spark-table__delete-icon");
                    button.Add(image);
                    button.clicked += () =>
                    {
                        if (button.userData is Entry<T> entry)
                            delete.Invoke(entry);
                    };
                    return button;
                },
                bindCell = (element, index) =>
                {
                    element.userData = entries[index];
                    element.SetEnabled(canDelete.Invoke());
                },
                unbindCell = (element, _) => element.userData = null
            });
        }

        protected static void AddEntryCopyMenu<T>(MultiColumnListView table, Func<T, string> getName) where T : class
        {
            table.AddManipulator(new ContextualMenuManipulator(evt =>
            {
                var element = evt.triggerEvent?.target as VisualElement;
                while (element != null && element != table)
                {
                    var entry = element.userData as Entry<T>;
                    if (entry == null && element.ClassListContains(BaseVerticalCollectionView.itemUssClassName))
                        entry = element.Q<Label>(className: "spark-table__cell")?.userData as Entry<T>;

                    if (entry != null)
                    {
                        var name = getName.Invoke(entry.Draft);
                        evt.menu.AppendAction("复制名字", _ => EditorGUIUtility.systemCopyBuffer = name);
                        return;
                    }

                    element = element.parent;
                }
            }));
        }

        protected abstract void Build(VisualElement root, string uiDirectory);

        protected static VisualElement CreatePlaceholder(string uiDirectory, string message, string buttonText, Action open)
        {
            var placeholder = LoadTemplate(uiDirectory, "PlaceholderPage.uxml").Instantiate();
            placeholder.AddToClassList("spark-page__view");
            placeholder.Q<Label>("placeholder-message").text = message;
            var button = new Button(open) { text = buttonText };
            button.AddToClassList("spark-empty__button");
            placeholder.Q(className: "spark-placeholder").Add(button);
            return placeholder;
        }

        protected static void CloneLayout(VisualElement root, string uiDirectory, string fileName)
        {
            LoadTemplate(uiDirectory, fileName).CloneTree(root);
        }

        protected static VisualTreeAsset LoadTemplate(string uiDirectory, string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{uiDirectory}/Pages/{fileName}");
        }

        protected static void SetVisible(VisualElement element, bool visible)
        {
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        protected static void SetIcon(VisualElement element, string iconName)
        {
            element.style.backgroundImage = new StyleBackground((Texture2D)EditorGUIUtility.IconContent(iconName).image);
        }
    }
}
