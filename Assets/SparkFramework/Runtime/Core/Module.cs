using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using UnityEngine;

namespace Spark.Runtime.Core
{
    /// <summary>
    /// 全局模块基类，由 Framework 注册和释放
    /// </summary>
    public abstract class Module
    {
        public bool IsDisposed { get; private set; }

        internal void Init()
        {
            OnInit();
        }

        internal void Dispose()
        {
            if (IsDisposed)
            {
                Log.Error($"[Spark.Framework]重复释放：{GetType().NiceFullName()}");
                return;
            }

            IsDisposed = true;
            OnDispose();
        }

        protected abstract void OnInit();
        protected abstract void OnDispose();
    }
}
