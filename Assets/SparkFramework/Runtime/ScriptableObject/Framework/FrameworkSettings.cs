using Spark.Runtime.Core;
using UnityEngine;

namespace Spark.Runtime.ScriptableObject
{
    /// <summary>
    /// 框架配置，包含启动 Stage 和各模块配置
    /// </summary>
    [CreateAssetMenu(menuName = "Spark/Framework Settings", fileName = "FrameworkSettings")]
    public sealed class FrameworkSettings : UnityEngine.ScriptableObject
    {
        [SerializeField, TypeName(typeof(Stage))] private string launchStageType;
        [SerializeField] private bool noSleep = true;
        [SerializeField] private bool runInBackground = true;

        [SerializeField] private AudioSettings audio = new AudioSettings();
        [SerializeField] private AssetSettings asset = new AssetSettings();
        [SerializeField] private PoolSettings pool = new PoolSettings();
        [SerializeField] private SaveSettings save = new SaveSettings();
        [SerializeField] private UISettings ui = new UISettings();

        public string LaunchStageType => launchStageType;
        public bool NoSleep => noSleep;
        public bool RunInBackground => runInBackground;

        public AudioSettings Audio => audio;
        public AssetSettings Asset => asset;
        public PoolSettings Pool => pool;
        public SaveSettings Save => save;
        public UISettings UI => ui;
    }
}