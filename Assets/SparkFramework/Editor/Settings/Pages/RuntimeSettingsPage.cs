using System;
using System.Collections.Generic;
using System.Linq;
using Spark.Runtime.Extensions;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// 将 Runtime 页面控件绑定到分组共用的配置草稿。
    /// </summary>
    internal abstract class RuntimeSettingsPage : SettingsPage
    {
        internal RuntimeSettingsDraft Draft { get; set; }

        protected void Bind<T>(BaseField<T> field, string path, Func<SerializedProperty, T> read, Action<SerializedProperty, T> write)
        {
            field.AddToClassList("spark-editable");
            field.SetValueWithoutNotify(read.Invoke(Draft.Properties.FindProperty(path)));
            field.RegisterValueChangedCallback(evt =>
            {
                write.Invoke(Draft.Properties.FindProperty(path), evt.newValue);
                Draft.Apply();
            });
        }

        protected void BindToggle(VisualElement root, string path)
        {
            Bind(root.Q<Toggle>(FieldName(path)), path, property => property.boolValue, (property, value) => property.boolValue = value);
        }

        protected void BindSlider(VisualElement root, string path)
        {
            Bind(root.Q<SliderInt>(FieldName(path)), path, property => property.intValue, (property, value) => property.intValue = value);
        }

        protected void BindObject(VisualElement root, string path)
        {
            var field = root.Q<ObjectField>(FieldName(path));
            var property = Draft.Properties.FindProperty(path);
            field.AddToClassList("spark-editable");
            field.BindProperty(property);
            field.TrackPropertyValue(property, _ => Draft.NotifyChanged());
        }

        protected void BindType(VisualElement root, string path, Type baseType)
        {
            var types = TypeNameDrawer.GetChoices(baseType);
            var field = root.Q<DropdownField>(FieldName(path));
            var names = new List<string>(types.Length + 2) { string.Empty };
            names.AddRange(types.Select(type => type.AssemblyQualifiedName));
            field.choices = new List<string> { "None" };
            field.choices.AddRange(types.Select(type => type.NiceFullName()));

            var property = Draft.Properties.FindProperty(path);
            var name = property.stringValue;
            var index = names.IndexOf(name);
            if (index < 0)
            {
                index = names.Count;
                names.Add(name);
                field.choices.Add($"失效：{name}");
            }

            field.AddToClassList("spark-editable");
            field.index = index;
            field.RegisterValueChangedCallback(_ =>
            {
                Draft.Properties.FindProperty(path).stringValue = names[field.index];
                Draft.Apply();
            });
        }

        protected static string FieldName(string path)
        {
            return path.Replace('.', '-');
        }
    }
}
