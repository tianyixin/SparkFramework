namespace Spark.Editor.Settings
{
    /// <summary>
    /// 配置面板中的页面。
    /// </summary>
    internal enum ESettingsPage
    {
        Framework,
        AudioModule,
        AssetModule,
        UIModule,
        Pool,
        Save,
        AudioCatalog,
        UIViews,
        EditorConfig,
        Build,
        DefineSymbol
    }

    /// <summary>
    /// 共用保存与草稿的页面分组。
    /// </summary>
    internal enum ESettingsGroup
    {
        Runtime,
        Editor,
        AudioCatalog,
        UIViews
    }

    /// <summary>
    /// 配置面板页面的分组判断。
    /// </summary>
    internal static class ESettingsPageExtensions
    {
        public static bool IsRuntime(this ESettingsPage page)
        {
            return page <= ESettingsPage.Save;
        }

        public static ESettingsGroup GetGroup(this ESettingsPage page)
        {
            return page switch
            {
                ESettingsPage.AudioCatalog => ESettingsGroup.AudioCatalog,
                ESettingsPage.UIViews => ESettingsGroup.UIViews,
                _ => page.IsRuntime() ? ESettingsGroup.Runtime : ESettingsGroup.Editor
            };
        }
    }
}
