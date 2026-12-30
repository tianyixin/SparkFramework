namespace Spark.Runtime.Core
{
    /// <summary>
    /// 可取消的句柄，取消后即视为已释放
    /// </summary>
    public interface ICancellationHandle : IDisposableObject
    {
        void Cancel();
    }
}