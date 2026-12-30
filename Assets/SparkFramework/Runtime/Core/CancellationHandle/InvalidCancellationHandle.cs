namespace Spark.Runtime.Core
{
    /// <summary>
    /// 始终处于已释放状态的空取消句柄
    /// </summary>
    public sealed class InvalidCancellationHandle : ICancellationHandle
    {
        public static readonly InvalidCancellationHandle Default = new InvalidCancellationHandle();

        public bool IsDisposed => true;

        public void Cancel()
        {
        }

        public void Dispose()
        {
        }
    }
}
