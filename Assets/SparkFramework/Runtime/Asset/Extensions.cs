using System.Threading;
using Cysharp.Threading.Tasks;
using YooAsset;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 资源模块内部扩展方法
    /// </summary>
    internal static class Extensions
    {
        /// <summary>
        /// 等待句柄完成，出错或取消时释放句柄
        /// </summary>
        internal static async UniTask WaitForCompletionAsync(this HandleBase handle, CancellationToken cancellationToken)
        {
            try
            {
                if (handle.IsDone == false)
                    await handle.WithCancellation(cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
            }
            catch
            {
                if (handle.IsValid)
                    handle.Dispose();
                throw;
            }
        }
    }
}
