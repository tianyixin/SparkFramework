using System;
using Cysharp.Threading.Tasks;
using Spark.Runtime.Asset;
using Spark.Runtime.Core;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using Spark.Runtime.ScriptableObject;
using UnityEngine;

namespace Spark.Runtime.Audio
{
    /// <summary>
    /// 声音播放句柄，持有 AudioSource 和片段占用，结束后归还
    /// </summary>
    internal sealed class AudioHandle : DisposableObject, IAudioHandle
    {
        internal static readonly AudioHandle Invalid = new AudioHandle();

        private readonly AudioDefinition definition;
        private readonly AudioSourcePool sourcePool;
        private readonly AudioClipPool clipPool;
        private readonly Action<AudioHandle> onReleased;

        private IAssetLease<AudioClip> assetLease;
        private string cachedClipKey;
        private AudioSource source;

        private float volume;
        private float pitch;
        private Vector3 position;

        private EAudioState state;
        private bool hasStarted;
        private bool selfPaused;
        private bool inheritedPaused;

        private readonly bool fadeIn;
        private AudioFade fade;

        private Action onCompleted;

        public string Key { get; }
        public EAudioGroup GroupType => definition.Group;
        internal bool IsValid => IsDisposed == false && state is EAudioState.Loading or EAudioState.Playing;
        internal EAudioState State => state is EAudioState.Invalid or EAudioState.Stopped ? state : IsPaused ? EAudioState.Paused : state;

        public event Action OnCompleted
        {
            add
            {
                if (IsDisposed)
                    value.Invoke();
                else
                    onCompleted += value;
            }
            remove => onCompleted -= value;
        }

        public float Volume
        {
            get => volume;
            set
            {
                if (IsValid == false)
                    return;

                volume = Mathf.Clamp01(value);
                if (source != null)
                    ApplyVolume();
            }
        }

        public float Pitch
        {
            get => pitch;
            set
            {
                if (IsValid == false)
                    return;

                pitch = Mathf.Clamp(value, 0f, 2f);
                if (source != null)
                    source.pitch = pitch;
            }
        }

        public Vector3 Position
        {
            get => position;
            set
            {
                if (IsValid == false)
                    return;

                position = value;
                if (source != null)
                    source.transform.position = position;
            }
        }

        private bool IsPaused => selfPaused || inheritedPaused;

        internal AudioHandle()
        {
            state = EAudioState.Invalid;
            IsDisposed = true;
        }

        internal AudioHandle(AudioDefinition definition, AudioPlaybackParameters parameters, Vector3 position, bool fadeIn, float fadeDuration,
            AudioSourcePool sourcePool, AudioClipPool clipPool, Action<AudioHandle> onReleased)
        {
            this.definition = definition;
            this.sourcePool = sourcePool;
            this.clipPool = clipPool;
            this.position = position;
            this.fadeIn = fadeIn;
            fade = new AudioFade(fadeDuration);
            this.onReleased = onReleased;
            Key = definition.Key;
            volume = parameters.Volume;
            pitch = parameters.Pitch;
            state = EAudioState.Loading;
            LoadAsync(parameters.Clip).SafeForget();
        }

        public void Pause()
        {
            if (IsValid == false || selfPaused)
                return;

            selfPaused = true;
            ApplyPause();
        }

        public void Resume()
        {
            if (IsValid == false || selfPaused == false)
                return;

            selfPaused = false;
            ApplyPause();
        }

        public void Stop(bool fade = false)
        {
            if (IsValid == false)
                return;

            state = EAudioState.Stopped;
            if (fade && this.fade.Duration > 0f && source != null && hasStarted && IsPaused == false && source.isPlaying && this.fade.Level > 0f)
            {
                this.fade.Start(0f);
                return;
            }

            CompleteCleanup();
        }

        internal void SetPaused(bool paused)
        {
            if (IsValid == false || inheritedPaused == paused)
                return;

            inheritedPaused = paused;
            ApplyPause();
        }

        internal void Tick(float deltaTime)
        {
            if (IsDisposed || hasStarted == false)
                return;

            if (definition.Loop == false && IsPaused == false && source.isPlaying == false)
            {
                CompleteCleanup();
                return;
            }

            if (fade.IsActive == false)
                return;

            var fadeCompleted = fade.Tick(deltaTime);
            ApplyVolume();

            if (fadeCompleted && state == EAudioState.Stopped)
                CompleteCleanup();
        }

        protected override void OnDispose()
        {
            state = EAudioState.Stopped;
            Release();
        }

        private async UniTask LoadAsync(AssetReference<AudioClip> clip)
        {
            var clipKey = clip.AssetGuid;
            if (definition.CacheClip && clipPool.TryGetCache(clipKey, out var audioClip))
                cachedClipKey = clipKey;
            else
            {
                var assetModule = Framework.Get<IAssetModule>();
                IAssetLease<AudioClip> loadedLease;
                try
                {
                    loadedLease = await assetModule.LoadAssetAsync(clip);
                }
                catch (Exception exception)
                {
                    Log.Exception(exception);
                    LoadFailed();
                    return;
                }

                if (IsValid == false || loadedLease == null || loadedLease.IsValid == false)
                {
                    loadedLease?.Dispose();
                    LoadFailed();
                    return;
                }

                if (definition.CacheClip)
                {
                    audioClip = clipPool.ClipLoaded(clipKey, loadedLease);
                    cachedClipKey = clipKey;
                }
                else
                {
                    assetLease = loadedLease;
                    audioClip = loadedLease.Asset;
                }
            }

            source = sourcePool.Rent(definition, audioClip, position, volume, pitch);
            source.transform.position = position;
            if (IsPaused == false)
                BeginPlayback();

            return;

            void LoadFailed()
            {
                if (IsValid == false)
                    return;

                Log.Error($"[Spark.Audio]音频加载失败：{clipKey}");
                CompleteCleanup();
            }
        }

        private void ApplyPause()
        {
            if (source == null)
                return;

            if (IsPaused)
            {
                if (hasStarted)
                    source.Pause();
                return;
            }

            if (hasStarted)
                source.UnPause();
            else
                BeginPlayback();
        }

        private void BeginPlayback()
        {
            state = EAudioState.Playing;
            hasStarted = true;
            if (fadeIn && fade.Duration > 0f)
            {
                fade.Level = 0f;
                fade.Start(1f);
            }
            else
                fade.Level = 1f;

            ApplyVolume();
            source.Play();
        }

        private void ApplyVolume()
        {
            source.volume = volume * fade.Level;
        }

        private void CompleteCleanup()
        {
            if (IsDisposed)
                return;

            state = EAudioState.Stopped;
            IsDisposed = true;
            Release();
        }

        private void Release()
        {
            fade.Stop();
            if (source != null)
                sourcePool.Return(source);
            if (cachedClipKey != null)
                clipPool.Return(cachedClipKey);
            assetLease?.Dispose();
            onReleased.Invoke(this);
            onCompleted?.Invoke();
            source = null;
            cachedClipKey = null;
            assetLease = null;
            onCompleted = null;
        }

        /// <summary>
        /// 音量淡入淡出的当前进度与目标音量
        /// </summary>
        private struct AudioFade
        {
            private float start;
            private float target;
            private float elapsed;

            public bool IsActive { get; private set; }
            public float Level { get; set; }
            public float Duration { get; }

            public AudioFade(float duration)
            {
                this = default;
                Level = 1f;
                Duration = duration;
            }

            public void Start(float target)
            {
                this.target = target;
                IsActive = true;
                start = Level;
                elapsed = 0f;
            }

            public bool Tick(float deltaTime)
            {
                elapsed += deltaTime;
                var progress = Mathf.Clamp01(elapsed / Duration);
                Level = Mathf.Lerp(start, target, progress);
                if (progress >= 1f)
                {
                    IsActive = false;
                    return true;
                }

                return false;
            }

            public void Stop()
            {
                IsActive = false;
            }
        }
    }
}