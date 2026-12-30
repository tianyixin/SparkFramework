using System;
using YooAsset;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 资源包初始化流程
    /// </summary>
    public interface IPackageOperation
    {
        /// <summary>
        /// 资源包名
        /// </summary>
        string PackageName { get; }

        /// <summary>
        /// 资源包版本，获取到版本后才有值
        /// </summary>
        string PackageVersion { get; }

        /// <summary>
        /// 开始初始化流程，订阅事件后调用
        /// </summary>
        void BeginUpdate();

        /// <summary>
        /// 进入新步骤时触发，参数为步骤名
        /// </summary>
        event Action<string> OnStepChanged;

        /// <summary>
        /// 初始化结束时触发
        /// </summary>
        event Action<EUpdateResult> OnFinished;

        /// <summary>
        /// 发现需要下载资源时触发，等待业务确认
        /// </summary>
        event Action<PackageUpdateInfo, Action<bool>> OnUpdateDetected;

        /// <summary>
        /// 下载进度变化时触发
        /// </summary>
        event Action<DownloadProgressChangedEventArgs> OnDownloadProgressChanged;
    }
}
