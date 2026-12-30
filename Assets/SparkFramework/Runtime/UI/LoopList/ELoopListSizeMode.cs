namespace Spark.Runtime.UI
{
    /// <summary>
    /// 循环列表 Cell 尺寸的来源，网格固定使用 cellSize
    /// </summary>
    public enum ELoopListSizeMode
    {
        /// <summary>
        /// 每个模板尺寸固定，取模板实例的尺寸
        /// </summary>
        Fixed,

        /// <summary>
        /// 由绑定时传入的 sizeProvider 按数据给出
        /// </summary>
        Provided,

        /// <summary>
        /// 绑定数据后由 Cell 自身布局组件计算
        /// </summary>
        Auto,
    }
}
