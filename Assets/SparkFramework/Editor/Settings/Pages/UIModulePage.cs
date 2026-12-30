using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// UI 模块页面：FrameworkSettings 中的 UI 配置。
    /// </summary>
    internal sealed class UIModulePage : RuntimeSettingsPage
    {
        public override string Title => "UI 模块";
        public override string Subtitle => "FrameworkSettings · UI";

        protected override void Build(VisualElement root, string uiDirectory)
        {
            CloneLayout(root, uiDirectory, "UIModulePage.uxml");

            var resolutionField = new Vector2Field("设计分辨率");
            resolutionField.AddToClassList("spark-field");
            root.Q("reference-resolution-slot").Add(resolutionField);
            Bind(resolutionField, "ui.referenceResolution", property => property.vector2Value, (property, value) => property.vector2Value = value);
            Bind(root.Q<Slider>("ui-matchWidthOrHeight"), "ui.matchWidthOrHeight", property => property.floatValue, (property, value) => property.floatValue = value);

            var sortingLayerField = root.Q<DropdownField>("ui-sortingLayer");
            sortingLayerField.choices = SortingLayer.layers.Select(layer => layer.name).ToList();
            var sortingLayer = Draft.Properties.FindProperty("ui.sortingLayer").stringValue;
            if (sortingLayerField.choices.Contains(sortingLayer) == false)
                sortingLayerField.choices.Add(sortingLayer);
            Bind(sortingLayerField, "ui.sortingLayer", property => property.stringValue, (property, value) => property.stringValue = value);

            var planeDistanceField = new FloatField("平面距离");
            planeDistanceField.AddToClassList("spark-field");
            root.Q("plane-distance-slot").Add(planeDistanceField);
            Bind(planeDistanceField, "ui.planeDistance", property => property.floatValue, (property, value) => property.floatValue = value);
        }
    }
}
