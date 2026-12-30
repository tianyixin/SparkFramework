using System;

namespace Spark.Runtime.Core
{
    /// <summary>
    /// 可查询释放状态的可释放对象
    /// </summary>
    public interface IDisposableObject : IDisposable
    {
        bool IsDisposed { get; }
    }
}