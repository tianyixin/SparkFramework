namespace Spark.Runtime.UI
{
    /// <summary>
    /// 界面打开完成事件参数
    /// </summary>
    public readonly struct UIViewOpenedArgs
    {
        /// <summary>
        /// 打开完成的界面
        /// </summary>
        public UIView View { get; }

        public UIViewOpenedArgs(UIView view)
        {
            View = view;
        }
    }
}
