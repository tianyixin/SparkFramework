using System;
using Spark.Runtime.Asset;
using Spark.Runtime.Audio;
using Spark.Runtime.Event;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using Spark.Runtime.Pool;
using Spark.Runtime.Save;
using Spark.Runtime.ScriptableObject;
using Spark.Runtime.Setting;
using Spark.Runtime.Timer;
using Spark.Runtime.UI;
using UnityEngine;

namespace Spark.Runtime.Core
{
    /// <summary>
    /// 框架入口，持有全局模块并驱动 Stage 切换
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    public sealed partial class Framework : MonoBehaviour
    {
        private static Framework instance;

        [SerializeField] private UIRoot uiRoot;
        [SerializeField] private FrameworkSettings settings;

        internal static Framework Instance => instance;

        /// <summary>
        /// 框架配置
        /// </summary>
        public static FrameworkSettings Settings => instance.settings;

        private void Awake()
        {
            if (instance != null)
            {
                Log.Error("[Spark.Framework]存在多个 Framework 实例");
                gameObject.Destroy();
                return;
            }

            instance = this;
            gameObject.DontDestroyOnLoad();
            gameObject.name = $"[{nameof(Framework)}]";

            Application.runInBackground = settings.RunInBackground;
            Screen.sleepTimeout = settings.NoSleep ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
            Application.lowMemory += OnApplicationLowMemory;

            Register<IEventModule, EventModule>();
            Register<ISaveModule, SaveModule>();
            Register<ISettingsModule, SettingsModule>();
            Register<ILoopModule, LoopModule>();
            Register<ITimerModule, TimerModule>();
            Register<IObjectPools, ObjectPools>();
            Register<IGameObjectPools, GameObjectPools>();
            Register<IAssetModule, AssetModule>();
            Register<IUIModule, UIModule>(new UIModule(uiRoot));
            Register<IAudioModule, AudioModule>();
            Log.Info("[Spark.Framework]框架初始化完成");
        }

        private void Start()
        {
            if (instance != this)
                return;

            var stageName = settings.LaunchStageType;
            var stageType = stageName.IsNullOrEmpty() ? null : Type.GetType(stageName);
            if (stageType == null || stageType.IsSubclassOf(typeof(Stage)) == false)
                throw new InvalidOperationException($"[Spark.Framework]启动 Stage 配置无效：{stageName}");

            SwitchAsync(stageType, () => (Stage)Activator.CreateInstance(stageType)).SafeForget();
        }

        private void OnDestroy()
        {
            if (instance != this)
                return;

            Application.lowMemory -= OnApplicationLowMemory;
            ReleaseStage();
            ReleaseModules();
            ClearEvents();
            instance = null;
            Log.Info("[Spark.Framework]框架已销毁");

            return;

            void ClearEvents()
            {
                OnStageChanged = null;
                OnApplicationPauseChanged = null;
                OnApplicationQuitting = null;
                OnLowMemory = null;
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private void OnApplicationFocus(bool hasFocus)
        {
            if (instance != this)
                return;

            Log.Info(hasFocus ? "[Spark.Framework]应用回到前台" : "[Spark.Framework]应用进入后台");
            OnApplicationPauseChanged?.Invoke(new ApplicationPauseChangedArgs(hasFocus == false));
        }
#else
        private void OnApplicationPause(bool pauseStatus)
        {
            if (instance != this)
                return;

            Log.Info(pauseStatus ? "[Spark.Framework]应用进入后台" : "[Spark.Framework]应用回到前台");
            OnApplicationPauseChanged?.Invoke(new ApplicationPauseChangedArgs(pauseStatus));
        }
#endif

        private void OnApplicationQuit()
        {
            if (instance != this)
                return;

            Log.Info("[Spark.Framework]应用退出");
            OnApplicationQuitting?.Invoke();
        }

        private void OnApplicationLowMemory()
        {
            Log.Warning("[Spark.Framework]系统内存不足");
            OnLowMemory?.Invoke();
        }
    }
}