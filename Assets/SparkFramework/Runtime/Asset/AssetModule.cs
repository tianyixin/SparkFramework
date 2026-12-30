using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Spark.Runtime.Core;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using Spark.Runtime.Pool;
using UnityEngine;
using UnityEngine.SceneManagement;
using YooAsset;
using Object = UnityEngine.Object;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 资源模块，基于 YooAsset 管理资源包和加载，并负责实例的池化与释放
    /// </summary>
    internal sealed class AssetModule : Module, IAssetModule
    {
        private const string ResPrefix = "res://";

        private AssetCleaner cleaner;
        private ResourcePackage defaultPackage;
        private GameObjectPools gameObjectPools;
        private PackageOperation packageOperation;

        private readonly Dictionary<string, ResourcePackage> packages = new Dictionary<string, ResourcePackage>();
        private readonly Dictionary<(string packageName, string assetPath), IGameObjectPoolHandle> pools = new Dictionary<(string packageName, string assetPath), IGameObjectPoolHandle>();

        protected override void OnInit()
        {
            YooAssets.Initialize(new YooAssetLogger());
            YooAssets.SetAsyncOperationMaxTimeSlice(Framework.Settings.Asset.AsyncOperationMaxTimeSlice);
            cleaner = new AssetCleaner(packages.Values);
            gameObjectPools = Framework.Get<GameObjectPools>();
        }

        protected override void OnDispose()
        {
            if (packageOperation != null)
            {
                packageOperation.OnFinished -= OnPackageFinished;
                packageOperation.Stop();
                packageOperation = null;
            }

            cleaner.Dispose();
            foreach (var pool in pools.Values.ToArray())
            {
                pool.Dispose();
            }

            defaultPackage = null;
            pools.Clear();
            packages.Clear();
            YooAssets.Destroy();
        }

        #region API

        public IPackageOperation InitPackage(string packageName)
        {
            if (IsPackageReady(packageName))
                throw new InvalidOperationException($"[Spark.Asset]资源包已就绪，不能重复初始化：{packageName}");

            if (packageOperation != null)
                throw new InvalidOperationException($"[Spark.Asset]已有资源包 {packageOperation.PackageName} 正在初始化");

            packageOperation = new PackageOperation(packageName);
            packageOperation.OnFinished += OnPackageFinished;
            return packageOperation;
        }

        public bool IsPackageReady(string packageName)
        {
            return packages.ContainsKey(packageName);
        }

        public void SetDefault(string packageName)
        {
            defaultPackage = packages.TryGetValue(packageName, out var package) ? package : throw new InvalidOperationException($"[Spark.Asset]资源包未就绪：{packageName}");
            Log.Info($"[Spark.Asset]设置默认资源包：{packageName}");
        }

        public void DisposePackage(string packageName)
        {
            if (packages.TryGetValue(packageName, out var package) == false)
                throw new InvalidOperationException($"[Spark.Asset]资源包未就绪：{packageName}");
            if (package == defaultPackage)
                throw new InvalidOperationException($"[Spark.Asset]默认资源包不允许手动销毁：{packageName}");

            Log.Info($"[Spark.Asset]销毁资源包：{packageName}");
            packages.Remove(packageName);
            var keys = pools.Keys.Where(key => key.packageName == packageName).ToArray();
            foreach (var key in keys)
            {
                pools[key].Dispose();
            }

            DestroyPackageAsync(package).SafeForget();
            return;

            static async UniTask DestroyPackageAsync(ResourcePackage package)
            {
                var operation = package.DestroyPackageAsync();
                await operation.ToUniTask();
                if (operation.Status != EOperationStatus.Succeeded)
                {
                    Log.Error($"[Spark.Asset]资源包销毁失败：{package.PackageName}，{operation.Error}");
                    return;
                }

                YooAssets.RemovePackage(package.PackageName);
            }
        }

        public IAssetLease LoadAsset(string location, string packageName = null)
        {
            if (TryGetAssetPath(location, out var assetPath))
                return new AssetLease(Resources.Load(assetPath), location);

            return new AssetLease(ResolvePackage(packageName).LoadAssetSync(location));
        }

        public IAssetLease<T> LoadAsset<T>(string location, string packageName = null) where T : Object
        {
            if (TryGetAssetPath(location, out var assetPath))
                return new AssetLease<T>(Resources.Load<T>(assetPath), location);

            return new AssetLease<T>(ResolvePackage(packageName).LoadAssetSync<T>(location));
        }

        public async UniTask<IAssetLease> LoadAssetAsync(string location, CancellationToken cancellationToken = default, string packageName = null)
        {
            if (TryGetAssetPath(location, out var assetPath))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var asset = await Resources.LoadAsync(assetPath).WithCancellation(cancellationToken);
                return new AssetLease(asset, location);
            }

            return await LoadAssetAsync(ResolvePackage(packageName), location, cancellationToken);
        }

        public async UniTask<IAssetLease<T>> LoadAssetAsync<T>(string location, CancellationToken cancellationToken = default, string packageName = null) where T : Object
        {
            if (TryGetAssetPath(location, out var assetPath))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var asset = await Resources.LoadAsync<T>(assetPath).WithCancellation(cancellationToken);
                return new AssetLease<T>(asset, location);
            }

            cancellationToken.ThrowIfCancellationRequested();
            var handle = ResolvePackage(packageName).LoadAssetAsync<T>(location);
            await handle.WaitForCompletionAsync(cancellationToken);
            return new AssetLease<T>(handle);
        }

        public IAssetLease<T> LoadAsset<T>(AssetReference<T> reference) where T : Object
        {
            var isSubAsset = reference.LocalFileId != 0;
            if (string.IsNullOrEmpty(reference.ResourcesPath) == false)
                return isSubAsset ? LoadResourcesSubAsset(reference) : LoadAsset<T>(ResPrefix + reference.ResourcesPath);

            var package = ResolvePackage(reference.PackageName);
            var assetInfo = package.GetAssetInfoByGuid(reference.AssetGuid, typeof(T));
            if (isSubAsset)
                return new SubAssetLease<T>(package.LoadSubAssetsSync(assetInfo), reference.SubAssetName);

            return new AssetLease<T>(package.LoadAssetSync(assetInfo));
        }

        public async UniTask<IAssetLease<T>> LoadAssetAsync<T>(AssetReference<T> reference, CancellationToken cancellationToken = default) where T : Object
        {
            cancellationToken.ThrowIfCancellationRequested();
            var isSubAsset = reference.LocalFileId != 0;
            if (string.IsNullOrEmpty(reference.ResourcesPath) == false)
                return isSubAsset ? LoadResourcesSubAsset(reference) : await LoadAssetAsync<T>(ResPrefix + reference.ResourcesPath, cancellationToken);

            var package = ResolvePackage(reference.PackageName);
            var assetInfo = package.GetAssetInfoByGuid(reference.AssetGuid, typeof(T));
            if (isSubAsset == false)
                return await LoadAssetAsync<T>(package, assetInfo, cancellationToken);

            var handle = package.LoadSubAssetsAsync(assetInfo);
            await handle.WaitForCompletionAsync(cancellationToken);
            return new SubAssetLease<T>(handle, reference.SubAssetName);
        }

        public ISubAssetsLease LoadSubAssets(string location, string packageName = null)
        {
            return new SubAssetsLease(ResolvePackage(packageName).LoadSubAssetsSync(location));
        }

        public async UniTask<ISubAssetsLease> LoadSubAssetsAsync(string location, CancellationToken cancellationToken = default, string packageName = null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var handle = ResolvePackage(packageName).LoadSubAssetsAsync(location);
            await handle.WaitForCompletionAsync(cancellationToken);
            return new SubAssetsLease(handle);
        }

        public IAssetGroup LoadAssetsGroup(IList<string> locations, string packageName = null)
        {
            var package = ResolvePackage(packageName);
            return new AssetGroup((location, cancellationToken) => LoadAssetAsync(package, location, cancellationToken), locations);
        }

        public SceneHandle LoadScene(string location, LocalPhysicsMode physicsMode = LocalPhysicsMode.None, string packageName = null)
        {
            Log.Info($"[Spark.Asset]加载场景：{location}");
            return ResolvePackage(packageName).LoadSceneSync(location, LoadSceneMode.Single, physicsMode);
        }

        public SceneHandle LoadAdditiveScene(string location, LocalPhysicsMode physicsMode = LocalPhysicsMode.None, string packageName = null)
        {
            Log.Info($"[Spark.Asset]叠加加载场景：{location}");
            return ResolvePackage(packageName).LoadSceneSync(location, LoadSceneMode.Additive, physicsMode);
        }

        public SceneHandle LoadSceneAsync(string location, LocalPhysicsMode physicsMode = LocalPhysicsMode.None, bool suspendLoad = false, string packageName = null)
        {
            Log.Info($"[Spark.Asset]加载场景：{location}");
            return ResolvePackage(packageName).LoadSceneAsync(location, LoadSceneMode.Single, physicsMode, allowSceneActivation: suspendLoad == false);
        }

        public SceneHandle LoadAdditiveSceneAsync(string location, LocalPhysicsMode physicsMode = LocalPhysicsMode.None, bool suspendLoad = false, string packageName = null)
        {
            Log.Info($"[Spark.Asset]叠加加载场景：{location}");
            return ResolvePackage(packageName).LoadSceneAsync(location, LoadSceneMode.Additive, physicsMode, allowSceneActivation: suspendLoad == false);
        }

        public GameObject Instantiate(string location, Transform parent = null, string packageName = null)
        {
            if (TryGetAssetPath(location, out _))
            {
                var resourcesKey = (ResPrefix, location);
                if (pools.TryGetValue(resourcesKey, out var resourcesPool))
                    return resourcesPool.Rent(parent);

                return InstantiateLoaded(resourcesKey, parent, LoadAsset<GameObject>(location));
            }

            var package = ResolvePackage(packageName);
            return Instantiate(package, package.GetAssetInfo(location, typeof(GameObject)), parent);
        }

        public async UniTask<GameObject> InstantiateAsync(string location, Transform parent = null, CancellationToken cancellationToken = default, string packageName = null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (TryGetAssetPath(location, out _))
            {
                var resourcesKey = (ResPrefix, location);
                if (pools.TryGetValue(resourcesKey, out var resourcesPool))
                    return resourcesPool.Rent(parent);

                return InstantiateLoaded(resourcesKey, parent, await LoadAssetAsync<GameObject>(location, cancellationToken));
            }

            var package = ResolvePackage(packageName);
            return await InstantiateAsync(package, package.GetAssetInfo(location, typeof(GameObject)), parent, cancellationToken);
        }

        public GameObject Instantiate(AssetReference<GameObject> reference, Transform parent = null)
        {
            if (string.IsNullOrEmpty(reference.ResourcesPath) == false)
                return Instantiate(ResPrefix + reference.ResourcesPath, parent);

            var package = ResolvePackage(reference.PackageName);
            return Instantiate(package, package.GetAssetInfoByGuid(reference.AssetGuid, typeof(GameObject)), parent);
        }

        public async UniTask<GameObject> InstantiateAsync(AssetReference<GameObject> reference, Transform parent = null, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrEmpty(reference.ResourcesPath) == false)
                return await InstantiateAsync(ResPrefix + reference.ResourcesPath, parent, cancellationToken);

            var package = ResolvePackage(reference.PackageName);
            return await InstantiateAsync(package, package.GetAssetInfoByGuid(reference.AssetGuid, typeof(GameObject)), parent, cancellationToken);
        }

        public void ReleaseInstance(GameObject instance)
        {
            if (instance.GetComponent<InstanceTracker>() is { } tracker)
                tracker.Release();
            else
                instance.Destroy();
        }

        public UniTask UnloadUnusedAsync(string packageName = null)
        {
            return cleaner.UnloadUnusedAsync(string.IsNullOrEmpty(packageName) ? null : ResolvePackage(packageName));
        }

        #endregion

        private void OnPackageFinished(EUpdateResult result)
        {
            packageOperation.OnFinished -= OnPackageFinished;
            if (result == EUpdateResult.Succeeded)
            {
                var package = packageOperation.Package;
                packages.Add(package.PackageName, package);
                defaultPackage ??= package;
            }

            packageOperation = null;
        }

        private GameObject Instantiate(ResourcePackage package, AssetInfo assetInfo, Transform parent)
        {
            var key = (package.PackageName, assetInfo.AssetPath);
            if (pools.TryGetValue(key, out var pool))
                return pool.Rent(parent);

            return InstantiateLoaded(key, parent, new AssetLease<GameObject>(package.LoadAssetSync(assetInfo)));
        }

        private async UniTask<GameObject> InstantiateAsync(ResourcePackage package, AssetInfo assetInfo, Transform parent, CancellationToken cancellationToken)
        {
            var key = (package.PackageName, assetInfo.AssetPath);
            if (pools.TryGetValue(key, out var pool))
                return pool.Rent(parent);

            return InstantiateLoaded(key, parent, await LoadAssetAsync<GameObject>(package, assetInfo, cancellationToken));
        }

        private GameObject InstantiateLoaded((string packageName, string assetPath) key, Transform parent, IAssetLease<GameObject> assetLease)
        {
            var needDispose = true;
            try
            {
                if (assetLease.IsValid == false)
                    return null;

                if (pools.TryGetValue(key, out var pool))
                    return pool.Rent(parent);

                var prefab = assetLease.Asset;
                var poolConfig = prefab.GetComponent<PrefabPoolConfig>();
                if (poolConfig != null && poolConfig.AutoPool)
                {
                    pool = gameObjectPools.Create(new GameObjectTemplate(assetLease, true), poolConfig, null, () => pools.Remove(key));
                    pools.Add(key, pool);
                    needDispose = false;
                    return pool.Rent(parent);
                }

                var instance = Object.Instantiate(prefab, parent);
                instance.GetOrAddComponent<InstanceTracker>().Bind(assetLease);
                needDispose = false;
                return instance;
            }
            finally
            {
                if (needDispose)
                    assetLease.Dispose();
            }
        }

        private ResourcePackage ResolvePackage(string packageName)
        {
            if (string.IsNullOrEmpty(packageName))
                return defaultPackage ?? throw new InvalidOperationException("[Spark.Asset]默认资源包未就绪");
            return packages.TryGetValue(packageName, out var package) ? package : throw new InvalidOperationException($"[Spark.Asset]资源包未就绪：{packageName}");
        }

        private static bool TryGetAssetPath(string location, out string assetPath)
        {
            if (location.StartsWith(ResPrefix, StringComparison.Ordinal) == false)
            {
                assetPath = null;
                return false;
            }

            assetPath = location.Substring(ResPrefix.Length);
            return true;
        }

        private static IAssetLease<T> LoadResourcesSubAsset<T>(AssetReference<T> reference) where T : Object
        {
            T subAsset = null;
            foreach (var asset in Resources.LoadAll<T>(reference.ResourcesPath))
            {
                if (asset.name == reference.SubAssetName)
                {
                    subAsset = asset;
                    break;
                }
            }

            return new AssetLease<T>(subAsset, $"{ResPrefix}{reference.ResourcesPath}#{reference.SubAssetName}");
        }

        private static async UniTask<IAssetLease> LoadAssetAsync(ResourcePackage package, string location, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var handle = package.LoadAssetAsync(location);
            await handle.WaitForCompletionAsync(cancellationToken);
            return new AssetLease(handle);
        }

        private static async UniTask<IAssetLease<T>> LoadAssetAsync<T>(ResourcePackage package, AssetInfo assetInfo, CancellationToken cancellationToken) where T : Object
        {
            cancellationToken.ThrowIfCancellationRequested();
            var handle = package.LoadAssetAsync(assetInfo);
            await handle.WaitForCompletionAsync(cancellationToken);
            return new AssetLease<T>(handle);
        }
    }
}