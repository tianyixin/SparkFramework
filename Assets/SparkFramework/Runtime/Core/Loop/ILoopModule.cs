namespace Spark.Runtime.Core
{
    /// <summary>
    /// 循环模块，驱动已登记对象的帧回调
    /// </summary>
    public interface ILoopModule
    {
        /// <summary>
        /// 登记循环对象，下一帧开始时加入循环
        /// </summary>
        void Register<T>(T t) where T : class, ILoopable;

        /// <summary>
        /// 注销循环对象，立即停止回调
        /// </summary>
        void Unregister<T>(T t) where T : class, ILoopable;
    }
}
