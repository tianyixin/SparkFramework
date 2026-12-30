using System;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// 存档页面：FrameworkSettings 中的 Save 配置。
    /// </summary>
    internal sealed class SavePage : RuntimeSettingsPage
    {
        public override string Title => "存档模块";
        public override string Subtitle => "FrameworkSettings · Save";

        internal static string ResolveDirectory(string directory)
        {
            try
            {
                return Path.GetFullPath(Path.Combine(Application.persistentDataPath, directory));
            }
            catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return null;
            }
        }

        protected override void Build(VisualElement root, string uiDirectory)
        {
            CloneLayout(root, uiDirectory, "SavePage.uxml");

            var settings = Draft.Value.Save;
            BindTextRow(root.Q("directory-row"), "save.slotDirectory", ResolveDirectory, root.Q<Label>("directory-error"));
            BindTextRow(root.Q("key-row"), "save.encryptionKey", value => value);

            ShowConstant("settings-prefs-key", settings.SettingsPrefsKey);
            ShowConstant("slot-index-prefs-key", settings.SlotIndexPrefsKey);
            ShowConstant("slot-prefs-key-prefix", settings.SlotPrefsKeyPrefix);
            ShowConstant("slot-file-extension", settings.SlotFileExtension);

            void ShowConstant(string name, string value)
            {
                var field = root.Q<TextField>(name);
                field.SetValueWithoutNotify(value);
                field.isReadOnly = true;
            }
        }

        private void BindTextRow(VisualElement row, string path, Func<string, string> display, Label error = null)
        {
            var field = row.Q<TextField>("value-field");
            var edit = row.Q<Button>("edit-button");
            var cancel = row.Q<Button>("cancel-button");
            edit.AddToClassList("spark-editable");
            cancel.AddToClassList("spark-editable");
            var previous = string.Empty;

            Bind(field, path, property => property.stringValue, (property, value) => property.stringValue = value);
            field.RegisterValueChangedCallback(evt =>
            {
                if (error != null)
                    SetVisible(error, display.Invoke(evt.newValue) == null);
            });

            edit.clicked += () =>
            {
                var value = Draft.Properties.FindProperty(path).stringValue;
                if (field.isReadOnly)
                {
                    previous = value;
                    field.SetValueWithoutNotify(value);
                    field.isReadOnly = false;
                    edit.text = "确定";
                    SetVisible(cancel, true);
                    field.Focus();
                }
                else if (display.Invoke(value) != null)
                {
                    ShowValue();
                }
            };
            cancel.clicked += () =>
            {
                field.value = previous;
                ShowValue();
            };
            ShowValue();

            void ShowValue()
            {
                var value = Draft.Properties.FindProperty(path).stringValue;
                var displayValue = display.Invoke(value);
                field.SetValueWithoutNotify(displayValue ?? value);
                field.isReadOnly = true;
                edit.text = "修改";
                SetVisible(cancel, false);
                if (error != null)
                    SetVisible(error, displayValue == null);
            }
        }
    }
}
