using UnityEngine.UIElements;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// 尚未搭建或规划中的占位页面。
    /// </summary>
    internal sealed class PlaceholderPage : SettingsPage
    {
        private readonly string message;

        public PlaceholderPage(string title, string subtitle, string assetPath, string message)
        {
            Title = title;
            Subtitle = subtitle;
            AssetPath = assetPath;
            this.message = message;
        }

        public override string Title { get; }
        public override string Subtitle { get; }
        public override string AssetPath { get; }

        protected override void Build(VisualElement root, string uiDirectory)
        {
            CloneLayout(root, uiDirectory, "PlaceholderPage.uxml");
            root.Q<Label>("placeholder-message").text = message;
        }
    }
}
