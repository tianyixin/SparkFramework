using System;

namespace Spark.Runtime.Core
{
    /// <summary>
    /// 资源释放集合，释放时按登记的逆序执行
    /// </summary>
    public interface IDisposableBag
    {
        /// <summary>
        /// 登记资源，集合已释放时立即释放
        /// </summary>
        void Add(IDisposable disposable);

        /// <summary>
        /// 登记释放回调，集合已释放时立即执行
        /// </summary>
        void Add(Action release);

        /// <summary>
        /// 移除登记的资源，不释放
        /// </summary>
        bool Remove(IDisposable disposable);

        /// <summary>
        /// 移除登记的释放回调，不执行
        /// </summary>
        bool Remove(Action release);
    }
}
