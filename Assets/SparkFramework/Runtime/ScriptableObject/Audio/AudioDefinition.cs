using System;
using System.Collections.Generic;
using Spark.Runtime.Asset;
using Spark.Runtime.Audio;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using UnityEngine;

namespace Spark.Runtime.ScriptableObject
{
    /// <summary>
    /// 单个声音的片段与播放参数
    /// </summary>
    [Serializable]
    public sealed class AudioDefinition
    {
        [SerializeField] private string key;
        [SerializeField] private AssetReference<AudioClip>[] clips = Array.Empty<AssetReference<AudioClip>>();
        [SerializeField] private bool cacheClip;
        [SerializeField] private EAudioGroup group;
        [SerializeField] private bool loop;
        [SerializeField] private int maxConcurrent;
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [SerializeField] private bool randomVolume;
        [SerializeField, Range(0f, 1f)] private float minVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float maxVolume = 1f;
        [SerializeField, Range(0f, 2f)] private float pitch = 1f;
        [SerializeField] private bool randomPitch;
        [SerializeField, Range(0f, 2f)] private float minPitch = 1f;
        [SerializeField, Range(0f, 2f)] private float maxPitch = 1f;
        [SerializeField] private bool is3D;
        [SerializeField] private AudioSpatialSettings spatialSettings = new AudioSpatialSettings();

        public string Key => key;
        public IReadOnlyList<AssetReference<AudioClip>> Clips => clips;
        public bool CacheClip => cacheClip;
        public EAudioGroup Group => group;
        public float Volume => volume;
        public float Pitch => pitch;
        public bool RandomVolume => randomVolume;
        public float MinVolume => minVolume;
        public float MaxVolume => maxVolume;
        public bool RandomPitch => randomPitch;
        public float MinPitch => minPitch;
        public float MaxPitch => maxPitch;
        public bool Loop => loop;
        public bool Is3D => is3D;
        public int MaxConcurrent => maxConcurrent;
        public AudioSpatialSettings SpatialSettings => spatialSettings;

        internal bool Validate()
        {
            if (key.IsNullOrEmpty())
            {
                Log.Error("[Spark.Audio]声音定义缺少 Key");
                return false;
            }

            if (clips == null || clips.Length == 0)
            {
                Log.Error($"[Spark.Audio]声音缺少候选片段：{key}");
                return false;
            }

            return true;
        }

        /// <summary>
        /// 三维声音的距离衰减参数
        /// </summary>
        [Serializable]
        public sealed class AudioSpatialSettings
        {
            [SerializeField, Range(0f, 10f)] private float minDistance = 1f;
            [SerializeField, Range(0f, 100f)] private float maxDistance = 100f;
            [SerializeField] private EAudioRolloffMode rolloffMode = EAudioRolloffMode.Logarithmic;

            public float MinDistance => minDistance;
            public float MaxDistance => maxDistance;
            public EAudioRolloffMode RolloffMode => rolloffMode;
        }
    }
}
