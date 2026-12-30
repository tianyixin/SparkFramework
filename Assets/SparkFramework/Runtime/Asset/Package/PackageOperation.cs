using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Spark.Runtime.Core;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using Spark.Runtime.ScriptableObject;
using UnityEngine;
using YooAsset;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 资源包初始化流程
    /// </summary>
    internal sealed class PackageOperation : IPackageOperation
    {
        private readonly AssetSettings settings;
        private readonly (string name, Func<CancellationToken, UniTask<EUpdateResult>> execute)[] steps;
        private CancellationTokenSource cancellationSource = new CancellationTokenSource();
        private ResourceDownloaderOperation downloader;

        public string PackageName { get; }
        public string PackageVersion { get; private set; }

        public event Action<string> OnStepChanged;
        public event Action<EUpdateResult> OnFinished;
        public event Action<PackageUpdateInfo, Action<bool>> OnUpdateDetected;
        public event Action<DownloadProgressChangedEventArgs> OnDownloadProgressChanged;

        private EPlayMode PlayMode { get; }
        private IRemoteService RemoteService { get; }

        internal ResourcePackage Package { get; private set; }

        internal PackageOperation(string packageName)
        {
            settings = Framework.Settings.Asset;
            PackageName = packageName;
#if UNITY_EDITOR
            PlayMode = AssetSettings.EditorPlayMode;
#else
            PlayMode = settings.PlayMode;
#endif
            Package = YooAssets.CreatePackage(PackageName);
            RemoteService = new PackageRemoteService(PackageName, settings.RemoteRootUrls);

            steps = CreateSteps();
        }

        public void BeginUpdate()
        {
            RunAsync().SafeForget();
        }

        internal void Stop()
        {
            cancellationSource.Cancel();
        }

        private async UniTask RunAsync()
        {
            var cancellationToken = cancellationSource.Token;
            Log.Info($"[Spark.Asset]资源包初始化开始：{PackageName}，{PlayMode}");
            try
            {
                var result = EUpdateResult.Succeeded;
                try
                {
                    foreach (var step in steps)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        Log.Info($"[Spark.Asset]资源包初始化步骤：{PackageName}，{step.name}");
                        OnStepChanged?.Invoke(step.name);
                        result = await step.execute.Invoke(cancellationToken);
                        if (result != EUpdateResult.Succeeded)
                            break;
                    }
                }
                catch (Exception exception)
                {
                    Log.Exception(exception);
                    result = EUpdateResult.Failed;
                }

                if (result != EUpdateResult.Succeeded)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    Log.Info($"[Spark.Asset]资源包初始化步骤：{PackageName}，{nameof(CleanupAsync)}");
                    OnStepChanged?.Invoke(nameof(CleanupAsync));
                    await CleanupAsync(cancellationToken);
                }

                Log.Info($"[Spark.Asset]资源包初始化结束：{PackageName}，{result}");
                OnFinished?.Invoke(result);
            }
            finally
            {
                Package = null;
                downloader = null;
                OnFinished = null;
                OnStepChanged = null;
                OnUpdateDetected = null;
                OnDownloadProgressChanged = null;
                cancellationSource.Dispose();
                cancellationSource = null;
            }
        }

        private (string name, Func<CancellationToken, UniTask<EUpdateResult>> execute)[] CreateSteps()
        {
            switch (PlayMode)
            {
                case EPlayMode.EditorSimulateMode:
                case EPlayMode.OfflinePlayMode:
                case EPlayMode.WebPlayMode:
                    return new (string, Func<CancellationToken, UniTask<EUpdateResult>>)[]
                    {
                        (nameof(InitializePackageAsync), InitializePackageAsync),
                        (nameof(ActivateManifestAsync), ActivateManifestAsync),
                        (nameof(ClearUnusedCacheAsync), ClearUnusedCacheAsync)
                    };
                case EPlayMode.HostPlayMode:
                    return new (string, Func<CancellationToken, UniTask<EUpdateResult>>)[]
                    {
                        (nameof(InitializePackageAsync), InitializePackageAsync),
                        (nameof(CheckUpdateAsync), CheckUpdateAsync),
                        (nameof(DownloadResourcesAsync), DownloadResourcesAsync),
                        (nameof(ActivateManifestAsync), ActivateManifestAsync),
                        (nameof(ClearUnusedCacheAsync), ClearUnusedCacheAsync)
                    };
                default:
                    throw new NotSupportedException($"[Spark.Asset]资源包初始化不支持运行模式：{PlayMode}");
            }
        }

        #region Steps

        private async UniTask<EUpdateResult> InitializePackageAsync(CancellationToken cancellationToken)
        {
            var options = CreateInitializationOptions();
            var operation = Package.InitializePackageAsync(options);
            await operation.WithCancellation(cancellationToken);
            if (operation.Status == EOperationStatus.Succeeded)
                return EUpdateResult.Succeeded;

            Log.Error($"[Spark.Asset]资源包初始化失败：{PackageName}，{operation.Error}");
            return EUpdateResult.Failed;

            InitializePackageOptions CreateInitializationOptions()
            {
                switch (PlayMode)
                {
                    case EPlayMode.EditorSimulateMode:
                        return new EditorSimulateModeOptions
                        {
                            EditorFileSystemParameters = FileSystemParameters.CreateDefaultEditorFileSystemParameters(EditorSimulateBuildInvoker.Build(PackageName, (int)EBundleType.VirtualAssetBundle).PackageRootDirectory)
                        };
                    case EPlayMode.OfflinePlayMode:
                        return new OfflinePlayModeOptions
                        {
                            BuiltinFileSystemParameters = ConfigureDecryptors(FileSystemParameters.CreateDefaultBuiltinFileSystemParameters())
                        };
                    case EPlayMode.HostPlayMode:
                        return new HostPlayModeOptions
                        {
                            BuiltinFileSystemParameters = ConfigureDecryptors(FileSystemParameters.CreateDefaultBuiltinFileSystemParameters()),
                            CacheFileSystemParameters = ConfigureDecryptors(FileSystemParameters.CreateDefaultSandboxFileSystemParameters(RemoteService))
                        };
                    case EPlayMode.WebPlayMode:
                        return new WebPlayModeOptions
                        {
                            WebServerFileSystemParameters = ConfigureDecryptors(FileSystemParameters.CreateDefaultWebServerFileSystemParameters()),
                            WebNetworkFileSystemParameters = ConfigureDecryptors(FileSystemParameters.CreateDefaultWebNetworkFileSystemParameters(RemoteService))
                        };
                    default:
                        throw new NotSupportedException($"[Spark.Asset]资源包初始化不支持运行模式：{PlayMode}");
                }
            }

            FileSystemParameters ConfigureDecryptors(FileSystemParameters parameters)
            {
                var manifestDecryptor = settings.CreateManifestDecryptor();
                var assetBundleDecryptor = settings.CreateAssetBundleDecryptor();
                if (manifestDecryptor != null)
                    parameters.AddParameter(EFileSystemParameter.ManifestDecryptor, manifestDecryptor);
                if (assetBundleDecryptor != null)
                    parameters.AddParameter(EFileSystemParameter.AssetBundleDecryptor, assetBundleDecryptor);
                return parameters;
            }
        }

        private async UniTask<EUpdateResult> CheckUpdateAsync(CancellationToken cancellationToken)
        {
            var versionRequest = Package.RequestPackageVersionAsync(new RequestPackageVersionOptions(true, settings.RequestTimeout));
            await versionRequest.WithCancellation(cancellationToken);
            if (versionRequest.Status != EOperationStatus.Succeeded)
            {
                Log.Error($"[Spark.Asset]资源包版本请求失败：{PackageName}，{versionRequest.Error}");
                return EUpdateResult.Failed;
            }

            PackageVersion = versionRequest.PackageVersion;
            Log.Info($"[Spark.Asset]资源包版本：{PackageName}，{PackageVersion}");
            var manifestPrefetch = Package.PrefetchManifestAsync(new PrefetchManifestOptions(PackageVersion, settings.RequestTimeout));
            await manifestPrefetch.WithCancellation(cancellationToken);
            if (manifestPrefetch.Status != EOperationStatus.Succeeded)
            {
                Log.Error($"[Spark.Asset]资源包清单预取失败：{PackageName}，{manifestPrefetch.Error}");
                return EUpdateResult.Failed;
            }

            downloader = manifestPrefetch.CreateResourceDownloader(new ResourceDownloaderOptions(settings.DownloadMaxConcurrency, settings.DownloadRetryCount));
            if (downloader.TotalDownloadCount == 0)
                return EUpdateResult.Succeeded;

            Log.Info($"[Spark.Asset]资源包需要下载：{PackageName}，{downloader.TotalDownloadCount} 个文件，{downloader.TotalDownloadBytes} 字节");
            var tcs = new UniTaskCompletionSource<bool>();
            var info = new PackageUpdateInfo(PackageVersion, downloader.TotalDownloadCount, downloader.TotalDownloadBytes);
            OnUpdateDetected?.Invoke(info, value => tcs.TrySetResult(value));
            var confirmed = await tcs.Task.AttachExternalCancellation(cancellationToken);
            return confirmed ? EUpdateResult.Succeeded : EUpdateResult.Cancelled;
        }

        private async UniTask<EUpdateResult> DownloadResourcesAsync(CancellationToken cancellationToken)
        {
            var operation = downloader;
            downloader = null;
            if (operation.TotalDownloadCount == 0)
                return EUpdateResult.Succeeded;

            operation.DownloadProgressChanged += ReportProgress;
            try
            {
                var progressChangedEventArgs = new DownloadProgressChangedEventArgs(PackageName, 0, operation.TotalDownloadCount, operation.TotalDownloadBytes, 0, 0);
                OnDownloadProgressChanged?.Invoke(progressChangedEventArgs);
                operation.StartDownload();
                await operation.WithCancellation(cancellationToken);
                if (operation.Status == EOperationStatus.Succeeded)
                {
                    Log.Info($"[Spark.Asset]资源包下载完成：{PackageName}");
                    return EUpdateResult.Succeeded;
                }

                Log.Error($"[Spark.Asset]资源包下载失败：{PackageName}，{operation.Error}");
                return EUpdateResult.Failed;
            }
            finally
            {
                operation.DownloadProgressChanged -= ReportProgress;
            }

            void ReportProgress(DownloadProgressChangedEventArgs args)
            {
                OnDownloadProgressChanged?.Invoke(args);
            }
        }

        private async UniTask<EUpdateResult> ActivateManifestAsync(CancellationToken cancellationToken)
        {
            if (PackageVersion.IsNullOrEmpty())
            {
                var versionRequest = Package.RequestPackageVersionAsync(new RequestPackageVersionOptions(true, settings.RequestTimeout));
                await versionRequest.WithCancellation(cancellationToken);
                if (versionRequest.Status != EOperationStatus.Succeeded)
                {
                    Log.Error($"[Spark.Asset]资源包版本请求失败：{PackageName}，{versionRequest.Error}");
                    return EUpdateResult.Failed;
                }

                PackageVersion = versionRequest.PackageVersion;
                Log.Info($"[Spark.Asset]资源包版本：{PackageName}，{PackageVersion}");
            }

            var manifestLoad = Package.LoadPackageManifestAsync(new LoadPackageManifestOptions(PackageVersion, settings.RequestTimeout));
            await manifestLoad.WithCancellation(cancellationToken);
            if (manifestLoad.Status == EOperationStatus.Succeeded)
                return EUpdateResult.Succeeded;

            Log.Error($"[Spark.Asset]资源包清单加载失败：{PackageName}，{manifestLoad.Error}");
            return EUpdateResult.Failed;
        }

        private async UniTask<EUpdateResult> ClearUnusedCacheAsync(CancellationToken cancellationToken)
        {
            var bundleCleanup = Package.ClearCacheAsync(new ClearCacheOptions(ClearCacheMethods.ClearUnusedBundleFiles));
            await bundleCleanup.WithCancellation(cancellationToken);
            if (bundleCleanup.Status != EOperationStatus.Succeeded)
                Log.Error($"[Spark.Asset]资源包缓存清理发生错误：{PackageName}，{bundleCleanup.Error}");

            var manifestCleanup = Package.ClearCacheAsync(new ClearCacheOptions(ClearCacheMethods.ClearUnusedManifestFiles));
            await manifestCleanup.WithCancellation(cancellationToken);
            if (manifestCleanup.Status != EOperationStatus.Succeeded)
                Log.Error($"[Spark.Asset]资源包清单缓存清理发生错误：{PackageName}，{manifestCleanup.Error}");

            return EUpdateResult.Succeeded;
        }

        private async UniTask CleanupAsync(CancellationToken cancellationToken)
        {
            var operation = Package.DestroyPackageAsync();
            await operation.WithCancellation(cancellationToken);
            if (operation.Status == EOperationStatus.Succeeded)
                YooAssets.RemovePackage(PackageName);
            else
                Log.Error($"[Spark.Asset]资源包销毁失败：{PackageName}，{operation.Error}");
        }

        #endregion
    }
}