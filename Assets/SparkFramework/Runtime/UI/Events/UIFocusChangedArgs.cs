namespace Spark.Runtime.UI
{
    /// <summary>
    /// 焦点窗口变化事件参数
    /// </summary>
    public readonly struct UIFocusChangedArgs
    {
        /// <summary>
        /// 之前的焦点窗口，没有时为 null
        /// </summary>
        public UIWindow Previous { get; }

        /// <summary>
        /// 当前的焦点窗口，没有时为 null
        /// </summary>
        public UIWindow Current { get; }

        public UIFocusChangedArgs(UIWindow previous, UIWindow current)
        {
            Previous = previous;
            Current = current;
        }
    }
}
