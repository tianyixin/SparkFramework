using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Spark.Runtime.Core;

namespace Spark.Runtime.Timer
{
    /// <summary>
    /// 定时器句柄，取消或释放后定时器结束
    /// </summary>
    public interface ITimerHandle : ICancellationHandle
    {
        /// <summary>
        /// 暂停计时
        /// </summary>
        void Pause();

        /// <summary>
        /// 恢复计时
        /// </summary>
        void Resume();

        /// <summary>
        /// 定时器结束时触发，结束后订阅会立即触发
        /// </summary>
        event Action OnCompleted;

        /// <summary>
        /// 等待定时器结束，令牌只取消本次等待
        /// </summary>
        UniTask WaitForCompletionAsync(CancellationToken cancellationToken);
    }
}
