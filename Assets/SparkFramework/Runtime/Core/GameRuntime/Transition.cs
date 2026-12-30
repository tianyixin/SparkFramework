using System;
using Cysharp.Threading.Tasks;

namespace Spark.Runtime.Core
{
    /// <summary>
    /// Stage 切换过程，基类不做任何表现直接切换
    /// </summary>
    public class Transition : IProgress<float, string>
    {
        public Transition(object parameter = null)
        {
            Parameter = parameter;
        }

        /// <summary>
        /// 传给 Stage 进入和退出的参数
        /// </summary>
        protected internal object Parameter { get; }

        /// <summary>
        /// 切换前的 Stage 类型，首次切换时为 null
        /// </summary>
        protected Type SourceType { get; private set; }

        /// <summary>
        /// 切换后的 Stage 类型
        /// </summary>
        protected Type TargetType { get; private set; }

        internal float ProgressStart { get; set; }

        internal void Bind(Type sourceType, Type targetType)
        {
            SourceType = sourceType;
            TargetType = targetType;
        }

        /// <summary>
        /// 退出当前 Stage 前调用
        /// </summary>
        protected internal virtual UniTask BeforeExitAsync() => UniTask.CompletedTask;

        /// <summary>
        /// 当前 Stage 退出后、创建目标 Stage 前调用
        /// </summary>
        protected internal virtual UniTask AfterExitAsync() => UniTask.CompletedTask;

        /// <summary>
        /// 目标 Stage 初始化后、进入前调用
        /// </summary>
        protected internal virtual UniTask BeforeEnterAsync() => UniTask.CompletedTask;

        /// <summary>
        /// 目标 Stage 进入完成后调用
        /// </summary>
        protected internal virtual UniTask AfterEnterAsync() => UniTask.CompletedTask;

        /// <summary>
        /// 接收整个切换的总进度，范围 0 到 1
        /// </summary>
        protected internal virtual void OnProgress(float progress, string message) { }

        void IProgress<float, string>.Report(float progress, string message) => OnProgress(ProgressStart + progress * 0.5f, message);
    }
}
