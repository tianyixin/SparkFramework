using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// 对象池页面：FrameworkSettings 中的 Pool 配置。
    /// </summary>
    internal sealed class PoolPage : RuntimeSettingsPage
    {
        public override string Title => "对象池模块";
        public override string Subtitle => "FrameworkSettings · Pool";

        protected override void Build(VisualElement root, string uiDirectory)
        {
            CloneLayout(root, uiDirectory, "PoolPage.uxml");

            var maxCacheField = new IntegerField("单池缓存数量上限");
            maxCacheField.AddToClassList("spark-field");
            root.Q("max-cache-slot").Add(maxCacheField);
            Bind(maxCacheField, "pool.maxCacheCount", property => property.intValue, (property, value) => property.intValue = value);
            var safetyCheckMode = root.Q<DropdownField>("pool-safetyCheckMode");
            safetyCheckMode.choices = new List<string> { "始终开启", "开发模式开启", "关闭" };
            Bind(safetyCheckMode, "pool.safetyCheckMode", property => safetyCheckMode.choices[property.enumValueIndex],
                (property, value) => property.enumValueIndex = safetyCheckMode.choices.IndexOf(value));
            BindSlider(root, "pool.defaultPoolConfig.prewarmCount");
            BindSlider(root, "pool.defaultPoolConfig.maxCacheCount");
            BindSlider(root, "pool.defaultPoolConfig.minReserveCount");
            BindSlider(root, "pool.defaultPoolConfig.minReservePercent");
            BindToggle(root, "pool.defaultPoolConfig.autoClean");
            BindToggle(root, "pool.defaultPoolConfig.autoRelease");
            BindToggle(root, "pool.autoExpand");
            BindSlider(root, "pool.expansionWindowSeconds");
            BindSlider(root, "pool.expansionTriggerCount");
            BindToggle(root, "pool.enableAutoCleanup");
            BindSlider(root, "pool.idleTtlSeconds");
            BindSlider(root, "pool.idlePoolClearSeconds");
            BindSlider(root, "pool.cleanupInterval");
            BindSlider(root, "pool.objectPoolsPerFrame");
            BindSlider(root, "pool.gameObjectPoolsPerFrame");

            var autoExpand = root.Q<Toggle>("pool-autoExpand");
            var expandFields = root.Q("expand-fields");
            expandFields.SetEnabled(autoExpand.value);
            autoExpand.RegisterValueChangedCallback(evt => expandFields.SetEnabled(evt.newValue));

            var autoCleanup = root.Q<Toggle>("pool-enableAutoCleanup");
            var cleanupFields = root.Q("cleanup-fields");
            var perFrameFields = root.Q("per-frame-fields");
            autoCleanup.RegisterValueChangedCallback(evt => UpdateCleanupFields(evt.newValue));
            UpdateCleanupFields(autoCleanup.value);

            var defaultAutoClean = root.Q<Toggle>("pool-defaultPoolConfig-autoClean");
            var reserveFields = root.Q("reserve-fields");
            reserveFields.SetEnabled(defaultAutoClean.value);
            defaultAutoClean.RegisterValueChangedCallback(evt => reserveFields.SetEnabled(evt.newValue));

            void UpdateCleanupFields(bool enabled)
            {
                cleanupFields.SetEnabled(enabled);
                perFrameFields.SetEnabled(enabled);
            }
        }
    }
}
