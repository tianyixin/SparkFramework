using System;

namespace Spark.Runtime.Core
{
    /// <summary>
    /// Stage 切换完成事件参数
    /// </summary>
    public readonly struct StageSwitchedArgs
    {
        /// <summary>
        /// 切换前的 Stage 类型，首次进入时为 null
        /// </summary>
        public Type From { get; }

        /// <summary>
        /// 切换后的 Stage 类型
        /// </summary>
        public Type To { get; }

        public StageSwitchedArgs(Type from, Type to)
        {
            From = from;
            To = to;
        }
    }
}
