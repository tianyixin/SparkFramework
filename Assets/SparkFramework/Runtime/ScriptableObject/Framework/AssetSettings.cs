using System;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using UnityEngine;
using YooAsset;

namespace Spark.Runtime.ScriptableObject
{
    /// <summary>
    /// 资源模块配置允许使用的运行模式。
    /// </summary>
    public enum EAssetPlayMode
    {
        OfflinePlayMode = EPlayMode.OfflinePlayMode,
        HostPlayMode = EPlayMode.HostPlayMode,
        WebPlayMode = EPlayMode.WebPlayMode
    }

    /// <summary>
    /// 资源模块配置。
    /// </summary>
    [Serializable]
    public sealed class AssetSettings
    {
#if UNITY_WEBGL
        [SerializeField] private EAssetPlayMode playMode = EAssetPlayMode.WebPlayMode;
#else
        [SerializeField] private EAssetPlayMode playMode = EAssetPlayMode.OfflinePlayMode;
#endif
        [SerializeField, Range(1, 50)] private int asyncOperationMaxTimeSlice = 20;
        [SerializeField] private string[] remoteRootUrls = Array.Empty<string>();
        [SerializeField, Range(0, 60)] private int requestTimeout = 30;
        [SerializeField, Range(0, 16)] private int downloadMaxConcurrency = 8;
        [SerializeField, Range(0, 3)] private int downloadRetryCount = 3;
        [SerializeField, Range(1, 120)] private int cleanupInterval = 60;

        [SerializeField, TypeName(typeof(IBundleDecryptor))] private string bundleDecryptorType;
        [SerializeField, TypeName(typeof(IManifestDecryptor))] private string manifestDecryptorType;

#if UNITY_EDITOR
        public static EPlayMode EditorPlayMode { get; set; } = EPlayMode.EditorSimulateMode;
#endif

        public EPlayMode PlayMode => (EPlayMode)playMode;
        public int AsyncOperationMaxTimeSlice => asyncOperationMaxTimeSlice;
        public string[] RemoteRootUrls => remoteRootUrls;
        public int RequestTimeout => requestTimeout;
        public int DownloadMaxConcurrency => downloadMaxConcurrency;
        public int DownloadRetryCount => downloadRetryCount;
        public int CleanupInterval => cleanupInterval;

        internal IBundleDecryptor CreateAssetBundleDecryptor()
        {
            return CreateDecryptor<IBundleDecryptor>(bundleDecryptorType);
        }

        internal IManifestDecryptor CreateManifestDecryptor()
        {
            return CreateDecryptor<IManifestDecryptor>(manifestDecryptorType);
        }

        private static T CreateDecryptor<T>(string typeName) where T : class
        {
            if (typeName.IsNullOrEmpty())
                return null;

            try
            {
                var type = Type.GetType(typeName, true);
                return (T)Activator.CreateInstance(type);
            }
            catch (Exception exception)
            {
                Log.Exception(exception);
                return null;
            }
        }
    }
}
