namespace Spark.Runtime.Pool
{
    /// <summary>
    /// 需要在归还时重置状态的池化对象
    /// </summary>
    public interface IPoolable
    {
        /// <summary>
        /// 归还到池时调用
        /// </summary>
        void OnReturn();
    }
}