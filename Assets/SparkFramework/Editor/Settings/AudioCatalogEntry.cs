using System;
using System.Linq;
using Spark.Runtime.Audio;
using UnityEditor;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// 声音配置中可在窗口内独立编辑的条目数据。
    /// </summary>
    internal sealed record AudioCatalogEntry
    {
        public string Key { get; init; } = string.Empty;
        public EAudioGroup Group { get; init; }
        public bool Loop { get; init; }
        public bool CacheClip { get; init; }
        public int MaxConcurrent { get; init; }
        public float Volume { get; init; } = 1f;
        public bool RandomVolume { get; init; }
        public float MinVolume { get; init; } = 1f;
        public float MaxVolume { get; init; } = 1f;
        public float Pitch { get; init; } = 1f;
        public bool RandomPitch { get; init; }
        public float MinPitch { get; init; } = 1f;
        public float MaxPitch { get; init; } = 1f;
        public bool Is3D { get; init; }
        public float MinDistance { get; init; } = 1f;
        public float MaxDistance { get; init; } = 100f;
        public EAudioRolloffMode RolloffMode { get; init; } = EAudioRolloffMode.Logarithmic;
        public ClipReference[] Clips { get; init; } = Array.Empty<ClipReference>();

        /// <summary>
        /// 声音片段在配置页中的引用数据。
        /// </summary>
        internal readonly struct ClipReference
        {
            public string AssetGuid { get; }
            public string PackageName { get; }
            public string ResourcesPath { get; }

            public ClipReference(string assetGuid, string packageName, string resourcesPath)
            {
                AssetGuid = assetGuid;
                PackageName = packageName;
                ResourcesPath = resourcesPath;
            }
        }

        public bool Matches(AudioCatalogEntry other)
        {
            return (this with { Clips = other.Clips }) == other && Clips.SequenceEqual(other.Clips);
        }

        // 按 GUID 重新计算各片段的 Resources 路径，没有变化时返回自身
        public AudioCatalogEntry WithResourcesPaths()
        {
            ClipReference[] clips = null;
            for (var index = 0; index < Clips.Length; index++)
            {
                var clip = Clips[index];
                var assetPath = AssetDatabase.GUIDToAssetPath(clip.AssetGuid);
                if (string.IsNullOrEmpty(assetPath) || AssetReferenceEditorUtility.IsInEditorDirectory(assetPath))
                    continue;

                var resourcesPath = AssetReferenceEditorUtility.GetResourcesPath(assetPath);
                if (resourcesPath == (clip.ResourcesPath ?? string.Empty))
                    continue;

                clips ??= (ClipReference[])Clips.Clone();
                clips[index] = new ClipReference(clip.AssetGuid, string.IsNullOrEmpty(resourcesPath) ? clip.PackageName : string.Empty, resourcesPath);
            }

            return clips == null ? this : this with { Clips = clips };
        }

        public static AudioCatalogEntry Read(SerializedProperty property)
        {
            using var clips = property.FindPropertyRelative("clips");
            var references = new ClipReference[clips.arraySize];
            for (var index = 0; index < references.Length; index++)
            {
                using var clip = clips.GetArrayElementAtIndex(index);
                references[index] = new ClipReference(
                    clip.FindPropertyRelative("assetGuid").stringValue,
                    clip.FindPropertyRelative("packageName").stringValue,
                    clip.FindPropertyRelative("resourcesPath").stringValue);
            }

            return new AudioCatalogEntry
            {
                Key = property.FindPropertyRelative("key").stringValue,
                Group = (EAudioGroup)property.FindPropertyRelative("group").intValue,
                Loop = property.FindPropertyRelative("loop").boolValue,
                CacheClip = property.FindPropertyRelative("cacheClip").boolValue,
                MaxConcurrent = property.FindPropertyRelative("maxConcurrent").intValue,
                Volume = property.FindPropertyRelative("volume").floatValue,
                RandomVolume = property.FindPropertyRelative("randomVolume").boolValue,
                MinVolume = property.FindPropertyRelative("minVolume").floatValue,
                MaxVolume = property.FindPropertyRelative("maxVolume").floatValue,
                Pitch = property.FindPropertyRelative("pitch").floatValue,
                RandomPitch = property.FindPropertyRelative("randomPitch").boolValue,
                MinPitch = property.FindPropertyRelative("minPitch").floatValue,
                MaxPitch = property.FindPropertyRelative("maxPitch").floatValue,
                Is3D = property.FindPropertyRelative("is3D").boolValue,
                MinDistance = property.FindPropertyRelative("spatialSettings.minDistance").floatValue,
                MaxDistance = property.FindPropertyRelative("spatialSettings.maxDistance").floatValue,
                RolloffMode = (EAudioRolloffMode)property.FindPropertyRelative("spatialSettings.rolloffMode").intValue,
                Clips = references
            };
        }

        public void Write(SerializedProperty property)
        {
            property.FindPropertyRelative("key").stringValue = Key;
            property.FindPropertyRelative("group").intValue = (int)Group;
            property.FindPropertyRelative("loop").boolValue = Loop;
            property.FindPropertyRelative("cacheClip").boolValue = CacheClip;
            property.FindPropertyRelative("maxConcurrent").intValue = MaxConcurrent;
            property.FindPropertyRelative("volume").floatValue = Volume;
            property.FindPropertyRelative("randomVolume").boolValue = RandomVolume;
            property.FindPropertyRelative("minVolume").floatValue = MinVolume;
            property.FindPropertyRelative("maxVolume").floatValue = MaxVolume;
            property.FindPropertyRelative("pitch").floatValue = Pitch;
            property.FindPropertyRelative("randomPitch").boolValue = RandomPitch;
            property.FindPropertyRelative("minPitch").floatValue = MinPitch;
            property.FindPropertyRelative("maxPitch").floatValue = MaxPitch;
            property.FindPropertyRelative("is3D").boolValue = Is3D;
            property.FindPropertyRelative("spatialSettings.minDistance").floatValue = MinDistance;
            property.FindPropertyRelative("spatialSettings.maxDistance").floatValue = MaxDistance;
            property.FindPropertyRelative("spatialSettings.rolloffMode").intValue = (int)RolloffMode;

            using var clips = property.FindPropertyRelative("clips");
            clips.arraySize = Clips.Length;
            for (var index = 0; index < Clips.Length; index++)
            {
                using var clip = clips.GetArrayElementAtIndex(index);
                var reference = Clips[index];
                clip.FindPropertyRelative("assetGuid").stringValue = reference.AssetGuid ?? string.Empty;
                clip.FindPropertyRelative("packageName").stringValue = reference.PackageName ?? string.Empty;
                clip.FindPropertyRelative("resourcesPath").stringValue = reference.ResourcesPath ?? string.Empty;
                clip.FindPropertyRelative("localFileId").longValue = 0;
                clip.FindPropertyRelative("subAssetName").stringValue = string.Empty;
            }
        }
    }
}
