using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.Scripting;

namespace Spark.Runtime.Core
{
    /// <summary>
    /// 顶层流程阶段，同一时间只有一个处于活动状态
    /// </summary>
    [RequireDerived]
    public abstract class Stage : IDisposableBagOwner
    {
        private DisposableBag disposableBag;
        private CancellationTokenSource cancellationSource;

        /// <summary>
        /// 随 Stage 释放的资源集合
        /// </summary>
        public IDisposableBag DisposableBag => disposableBag;

        /// <summary>
        /// Stage 开始退出时取消的令牌
        /// </summary>
        public CancellationToken CancellationToken => cancellationSource.Token;

        /// <summary>
        /// 创建后、进入前调用
        /// </summary>
        protected internal abstract void OnInit();

        /// <summary>
        /// 进入 Stage
        /// </summary>
        protected internal abstract UniTask OnEnterAsync(object parameter, IProgress<float, string> progress);

        /// <summary>
        /// 退出 Stage，调用前已取消 CancellationToken
        /// </summary>
        protected internal abstract UniTask OnExitAsync(object parameter, IProgress<float, string> progress);

        /// <summary>
        /// 退出完成或框架销毁时调用
        /// </summary>
        protected internal abstract void OnDispose();

        internal void Init()
        {
            cancellationSource = new CancellationTokenSource();
            disposableBag = new DisposableBag();
            disposableBag.Add(cancellationSource);
            OnInit();
        }

        internal async UniTask ExitAsync(object parameter, IProgress<float, string> progress)
        {
            cancellationSource.Cancel();
            await OnExitAsync(parameter, progress);
            Dispose();
        }

        internal void Dispose()
        {
            disposableBag.Dispose();
            OnDispose();
        }
    }
}
