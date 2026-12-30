namespace Spark.Runtime.UI
{
    /// <summary>
    /// 界面关闭完成事件参数
    /// </summary>
    public readonly struct UIViewClosedArgs
    {
        /// <summary>
        /// 关闭完成的界面，回调结束后实例会被回收
        /// </summary>
        public UIView View { get; }

        public UIViewClosedArgs(UIView view)
        {
            View = view;
        }
    }
}
