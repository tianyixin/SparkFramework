using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using YooAsset;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 资源模块，未指定资源包时使用默认资源包
    /// </summary>
    public interface IAssetModule
    {
        /// <summary>
        /// 创建资源包初始化流程，同一时间只能有一个资源包在初始化
        /// </summary>
        IPackageOperation InitPackage(string packageName);

        /// <summary>
        /// 资源包是否已初始化完成
        /// </summary>
        bool IsPackageReady(string packageName);

        /// <summary>
        /// 设置默认资源包
        /// </summary>
        void SetDefault(string packageName);

        /// <summary>
        /// 销毁资源包及其自动创建的对象池，默认资源包不可销毁
        /// </summary>
        void DisposePackage(string packageName);

        /// <summary>
        /// 同步加载资源，res:// 开头的地址从 Resources 加载
        /// </summary>
        IAssetLease LoadAsset(string location, string packageName = null);

        /// <summary>
        /// 异步加载资源，res:// 开头的地址从 Resources 加载
        /// </summary>
        UniTask<IAssetLease> LoadAssetAsync(string location, CancellationToken cancellationToken = default, string packageName = null);

        /// <summary>
        /// 同步加载资源，res:// 开头的地址从 Resources 加载
        /// </summary>
        IAssetLease<T> LoadAsset<T>(string location, string packageName = null) where T : Object;

        /// <summary>
        /// 异步加载资源，res:// 开头的地址从 Resources 加载
        /// </summary>
        UniTask<IAssetLease<T>> LoadAssetAsync<T>(string location, CancellationToken cancellationToken = default, string packageName = null) where T : Object;

        /// <summary>
        /// 按资源引用同步加载主资源或子资源
        /// </summary>
        IAssetLease<T> LoadAsset<T>(AssetReference<T> reference) where T : Object;

        /// <summary>
        /// 按资源引用异步加载主资源或子资源
        /// </summary>
        UniTask<IAssetLease<T>> LoadAssetAsync<T>(AssetReference<T> reference, CancellationToken cancellationToken = default) where T : Object;

        /// <summary>
        /// 同步加载子资源
        /// </summary>
        ISubAssetsLease LoadSubAssets(string location, string packageName = null);

        /// <summary>
        /// 异步加载子资源
        /// </summary>
        UniTask<ISubAssetsLease> LoadSubAssetsAsync(string location, CancellationToken cancellationToken = default, string packageName = null);

        /// <summary>
        /// 批量异步加载资源
        /// </summary>
        IAssetGroup LoadAssetsGroup(IList<string> locations, string packageName = null);

        /// <summary>
        /// 同步加载场景并替换当前场景
        /// </summary>
        SceneHandle LoadScene(string location, LocalPhysicsMode physicsMode = LocalPhysicsMode.None, string packageName = null);

        /// <summary>
        /// 同步叠加加载场景
        /// </summary>
        SceneHandle LoadAdditiveScene(string location, LocalPhysicsMode physicsMode = LocalPhysicsMode.None, string packageName = null);

        /// <summary>
        /// 异步加载场景并替换当前场景，可暂停在激活前
        /// </summary>
        SceneHandle LoadSceneAsync(string location, LocalPhysicsMode physicsMode = LocalPhysicsMode.None, bool suspendLoad = false, string packageName = null);

        /// <summary>
        /// 异步叠加加载场景，可暂停在激活前
        /// </summary>
        SceneHandle LoadAdditiveSceneAsync(string location, LocalPhysicsMode physicsMode = LocalPhysicsMode.None, bool suspendLoad = false, string packageName = null);

        /// <summary>
        /// 同步创建实例，预制体开启自动池化时从池中租借
        /// </summary>
        GameObject Instantiate(string location, Transform parent = null, string packageName = null);

        /// <summary>
        /// 异步创建实例，预制体开启自动池化时从池中租借
        /// </summary>
        UniTask<GameObject> InstantiateAsync(string location, Transform parent = null, CancellationToken cancellationToken = default, string packageName = null);

        /// <summary>
        /// 按预制体引用同步创建实例，预制体开启自动池化时从池中租借
        /// </summary>
        GameObject Instantiate(AssetReference<GameObject> reference, Transform parent = null);

        /// <summary>
        /// 按预制体引用异步创建实例，预制体开启自动池化时从池中租借
        /// </summary>
        UniTask<GameObject> InstantiateAsync(AssetReference<GameObject> reference, Transform parent = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// 释放实例，池化实例归还到池，其他实例直接销毁
        /// </summary>
        void ReleaseInstance(GameObject instance);

        /// <summary>
        /// 卸载未使用的资源，未指定资源包时卸载全部资源包
        /// </summary>
        UniTask UnloadUnusedAsync(string packageName = null);
    }
}
