using System;
using System.Collections.Generic;
using Spark.Runtime.ScriptableObject;
using UnityEditor.UIElements;
using UnityEngine.UIElements;
using YooAsset;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// 资源模块页面：FrameworkSettings 中的 Asset 配置。
    /// </summary>
    internal sealed class AssetModulePage : RuntimeSettingsPage
    {
        public override string Title => "资源模块";
        public override string Subtitle => "FrameworkSettings · Asset";

        protected override void Build(VisualElement root, string uiDirectory)
        {
            CloneLayout(root, uiDirectory, "AssetModulePage.uxml");
            var playMode = root.Q<DropdownField>("play-mode-field");
            playMode.choices = new List<string>(Enum.GetNames(typeof(EAssetPlayMode)));
            Bind(playMode, "asset.playMode", property => ((EAssetPlayMode)property.intValue).ToString(),
                (property, value) => property.intValue = (int)Enum.Parse<EAssetPlayMode>(value));

            BindSlider(root, "asset.asyncOperationMaxTimeSlice");
            BindSlider(root, "asset.requestTimeout");
            BindSlider(root, "asset.downloadMaxConcurrency");
            BindSlider(root, "asset.downloadRetryCount");
            BindSlider(root, "asset.cleanupInterval");
            BindType(root, "asset.bundleDecryptorType", typeof(IBundleDecryptor));
            BindType(root, "asset.manifestDecryptorType", typeof(IManifestDecryptor));

            var urls = root.Q<PropertyField>("remote-url-list");
            urls.BindProperty(Draft.Properties.FindProperty("asset.remoteRootUrls"));
            urls.TrackSerializedObjectValue(Draft.Properties, _ => Draft.NotifyChanged());
        }
    }
}
