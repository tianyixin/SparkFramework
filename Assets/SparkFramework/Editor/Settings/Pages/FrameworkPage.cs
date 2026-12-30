using Spark.Runtime.Core;
using UnityEngine.UIElements;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// 框架设置页面：启动 Stage 与通用开关。
    /// </summary>
    internal sealed class FrameworkPage : RuntimeSettingsPage
    {
        public override string Title => "框架设置";
        public override string Subtitle => "FrameworkSettings · 启动与通用设置";

        protected override void Build(VisualElement root, string uiDirectory)
        {
            CloneLayout(root, uiDirectory, "FrameworkPage.uxml");
            BindType(root, "launchStageType", typeof(Stage));
            BindToggle(root, "noSleep");
            BindToggle(root, "runInBackground");
        }
    }
}
