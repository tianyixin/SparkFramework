using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Spark.Runtime.Core;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using Spark.Runtime.Timer;
using UnityEngine;
using YooAsset;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 定时及低内存时卸载未使用的资源
    /// </summary>
    internal sealed class AssetCleaner
    {
        private IReadOnlyCollection<ResourcePackage> packages;
        private ITimerHandle timer;

        internal AssetCleaner(IReadOnlyCollection<ResourcePackage> packages)
        {
            this.packages = packages;
            ResetTimer();
            Framework.OnLowMemory += OnLowMemory;
        }

        internal void Dispose()
        {
            timer?.Cancel();
            timer = null;
            Framework.OnLowMemory -= OnLowMemory;
        }

        internal UniTask UnloadUnusedAsync(ResourcePackage package = null)
        {
            Log.Info($"[Spark.Asset]卸载未使用资源：{package?.PackageName ?? "全部资源包"}");
            ResourcePackage[] targets = null;
            if (package == null)
            {
                ResetTimer();
                targets = packages.ToArray();
            }
            else
                targets = new[] { package };

            return CleanupAsync(targets);
        }

        private void ResetTimer()
        {
            timer?.Cancel();
            var timerModule = Framework.Get<ITimerModule>();
            timer = timerModule.SetRepeat(Framework.Settings.Asset.CleanupInterval, OnAutoCleanup, updateType: ETimerUpdateType.Realtime);
        }

        private void OnAutoCleanup(ITimerHandle handle)
        {
            Log.Info("[Spark.Asset]定时卸载未使用资源");
            CleanupAsync(packages.ToArray()).SafeForget();
        }

        private void OnLowMemory()
        {
            UnloadUnusedAsync().SafeForget();
        }

        private async UniTask CleanupAsync(ResourcePackage[] targets)
        {
            await UniTask.WhenAll(targets.Select(UnloadPackageAsync));
            await Resources.UnloadUnusedAssets();
            return;

            async UniTask UnloadPackageAsync(ResourcePackage package)
            {
                var operation = package.UnloadUnusedAssetsAsync();
                await operation.ToUniTask();
                if (operation.Status == EOperationStatus.Failed)
                    Log.Error($"[Spark.Asset]资源包清理失败：{package.PackageName}，{operation.Error}");
            }
        }
    }
}