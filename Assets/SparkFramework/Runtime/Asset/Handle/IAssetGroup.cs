using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Spark.Runtime.Core;
using YooAsset;
using Object = UnityEngine.Object;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 资源组，批量加载并统一持有资源，取消即释放
    /// </summary>
    public interface IAssetGroup : ICancellationHandle
    {
        /// <summary>
        /// 是否已结束加载
        /// </summary>
        bool IsDone { get; }

        /// <summary>
        /// 成功数量变化时触发，订阅时立即触发一次
        /// </summary>
        event Action<(int succeeded, int total)> OnProgress;

        /// <summary>
        /// 加载结束时触发，已结束时订阅会立即触发
        /// </summary>
        event Action<EOperationStatus> OnCompleted;

        /// <summary>
        /// 加载状态，全部成功才为成功
        /// </summary>
        EOperationStatus Status { get; }

        /// <summary>
        /// 加载进度
        /// </summary>
        (int succeeded, int total) Progress { get; }

        /// <summary>
        /// 已成功加载的资源，按地址顺序排列
        /// </summary>
        IReadOnlyList<Object> Assets { get; }

        /// <summary>
        /// 指定地址的资源是否加载成功
        /// </summary>
        bool IsValid(string location);

        /// <summary>
        /// 获取指定地址的资源，未成功时为 null
        /// </summary>
        Object GetAsset(string location);

        /// <summary>
        /// 获取指定地址的资源，未成功时为 null
        /// </summary>
        T GetAsset<T>(string location) where T : Object;

        /// <summary>
        /// 等待加载结束，令牌只取消本次等待
        /// </summary>
        UniTask<EOperationStatus> WaitForCompletionAsync(CancellationToken cancellationToken = default);
    }
}