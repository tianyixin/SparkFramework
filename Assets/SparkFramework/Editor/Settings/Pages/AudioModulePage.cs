using UnityEngine.UIElements;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// 声音模块页面：FrameworkSettings 中的 Audio 配置。
    /// </summary>
    internal sealed class AudioModulePage : RuntimeSettingsPage
    {
        public override string Title => "声音模块";
        public override string Subtitle => "FrameworkSettings · Audio";

        protected override void Build(VisualElement root, string uiDirectory)
        {
            CloneLayout(root, uiDirectory, "AudioModulePage.uxml");
            BindObject(root, "audio.catalog");
            BindObject(root, "audio.mixer");
            BindObject(root, "audio.sourcePrefab");
            BindObject(root, "audio.musicGroup");
            BindObject(root, "audio.ambientGroup");
            BindObject(root, "audio.voiceGroup");
            BindObject(root, "audio.sfxGroup");
            BindObject(root, "audio.uiGroup");
            Bind(root.Q<Slider>("audio-fadeDuration"), "audio.fadeDuration", property => property.floatValue, (property, value) => property.floatValue = value);
            BindSlider(root, "audio.cacheIdleClearSeconds");
            BindSlider(root, "audio.cleanupInterval");
        }
    }
}
