namespace Spark.Runtime.UI
{
    /// <summary>
    /// 跳转时目标项在视口中的对齐位置
    /// </summary>
    public enum ELoopListAlign
    {
        /// <summary>
        /// 对齐视口起始端（纵向为顶部，横向为左侧），首行包含起始 padding
        /// </summary>
        Start,

        /// <summary>
        /// 对齐视口中心
        /// </summary>
        Center,

        /// <summary>
        /// 对齐视口末端（纵向为底部，横向为右侧），末行包含末端 padding
        /// </summary>
        End,
    }
}
