namespace Spark.Runtime.Core
{
    /// <summary>
    /// 持有资源释放集合的对象
    /// </summary>
    public interface IDisposableBagOwner
    {
        IDisposableBag DisposableBag { get; }
    }
}