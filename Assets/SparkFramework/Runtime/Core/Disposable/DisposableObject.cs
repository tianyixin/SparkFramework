using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using UnityEngine;

namespace Spark.Runtime.Core
{
    /// <summary>
    /// 可释放对象基类
    /// </summary>
    public abstract class DisposableObject : IDisposableObject
    {
        public virtual bool IsDisposed { get; protected set; }

        protected abstract void OnDispose();

        public void Dispose()
        {
            if (IsDisposed)
            {
                Log.Warning($"[Spark.Framework]重复释放：{GetType().NiceFullName()}");
                return;
            }

            IsDisposed = true;
            OnDispose();
        }

        ~DisposableObject()
        {
            if (IsDisposed == false)
                Log.Warning($"[Spark.Framework]对象未释放：{GetType().NiceFullName()}");
        }
    }
}