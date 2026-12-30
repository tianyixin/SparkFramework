namespace Spark.Editor.Settings
{
    /// <summary>
    /// 配置面板左侧导航的一行，可以是分组标题或页面入口。
    /// </summary>
    internal sealed class SettingsNavItem
    {
        private SettingsNavItem(string title, ESettingsPage? page)
        {
            Title = title;
            Page = page;
        }

        public string Title { get; }
        public ESettingsPage? Page { get; }
        public bool IsGroup => Page == null;

        public static SettingsNavItem Group(string title)
        {
            return new SettingsNavItem(title, null);
        }

        public static SettingsNavItem Entry(ESettingsPage page, string title)
        {
            return new SettingsNavItem(title, page);
        }
    }

    /// <summary>
    /// 导航项右侧状态文字的类型。
    /// </summary>
    internal enum ESettingsNavStatus
    {
        None,
        Error,
        Warning,
        Planned
    }
}
