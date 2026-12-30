using System;
using Spark.Runtime.Audio;
using UnityEngine;
using UnityEngine.Audio;

namespace Spark.Runtime.ScriptableObject
{
    /// <summary>
    /// 声音模块配置，时间单位为秒
    /// </summary>
    [Serializable]
    public sealed class AudioSettings
    {
        [SerializeField] private AudioCatalog catalog;
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup ambientGroup;
        [SerializeField] private AudioMixerGroup voiceGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioMixerGroup uiGroup;
        [SerializeField] private GameObject sourcePrefab;
        [SerializeField, Range(0f, 1f)] private float fadeDuration = 0.2f;
        [SerializeField, Range(0f, 600)] private int cacheIdleClearSeconds = 120;
        [SerializeField, Range(1, 120)] private int cleanupInterval = 30;

        public AudioCatalog Catalog => catalog;
        public AudioMixer Mixer => mixer;
        public AudioMixerGroup MusicGroup => musicGroup;
        public AudioMixerGroup AmbientGroup => ambientGroup;
        public AudioMixerGroup VoiceGroup => voiceGroup;
        public AudioMixerGroup SfxGroup => sfxGroup;
        public AudioMixerGroup UIGroup => uiGroup;
        public GameObject SourcePrefab => sourcePrefab;
        public float FadeDuration => Mathf.Clamp01(fadeDuration);
        public int CacheIdleClearSeconds => cacheIdleClearSeconds;
        public int CleanupInterval => cleanupInterval;
    }
}