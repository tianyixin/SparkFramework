using System;
using System.Collections.Generic;
using System.Threading;
using Spark.Runtime.Logger;
using UnityEngine;

namespace Spark.Runtime.Core
{
    /// <summary>
    /// 资源释放集合，释放时按登记的逆序执行并隔离单项异常
    /// </summary>
    public sealed class DisposableBag : DisposableObject, IDisposableBag
    {
        private readonly List<object> entries = new List<object>();

        public void Add(IDisposable disposable)
        {
            if (disposable == null)
            {
                Log.Error($"[Spark.Framework]添加目标为空：{nameof(disposable)}");
                return;
            }

            if (IsDisposed)
            {
                Release(disposable);
                return;
            }

            foreach (var entry in entries)
            {
                if (entry is IDisposable current && ReferenceEquals(current, disposable))
                    return;
            }

            entries.Add(disposable);
        }

        public void Add(Action release)
        {
            if (release == null)
            {
                Log.Error($"[Spark.Framework]添加目标为空：{nameof(release)}");
                return;
            }

            if (IsDisposed)
            {
                release.Invoke();
                return;
            }

            if (entries.Contains(release)) return;

            entries.Add(release);
        }

        public bool Remove(IDisposable disposable)
        {
            for (var i = 0; i < entries.Count; i++)
            {
                if (entries[i] is IDisposable current && ReferenceEquals(current, disposable))
                {
                    entries.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        public bool Remove(Action release)
        {
            for (var i = 0; i < entries.Count; i++)
            {
                if (entries[i] is Action current && current == release)
                {
                    entries.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        protected override void OnDispose()
        {
            for (var i = entries.Count - 1; i >= 0; i--)
            {
                var entry = entries[i];
                try
                {
                    if (entry is IDisposable disposable)
                        Release(disposable);
                    else
                        ((Action)entry).Invoke();
                }
                catch (Exception exception)
                {
                    Log.Exception(exception);
                }
            }

            entries.Clear();
        }

        private static void Release(IDisposable disposable)
        {
            if (disposable is CancellationTokenSource source)
            {
                try
                {
                    source.Cancel();
                }
                finally
                {
                    source.Dispose();
                }
            }
            else
                disposable.Dispose();
        }
    }
}