using System.Collections.Generic;
using Spark.Runtime.ScriptableObject;
using UnityEngine;

namespace Spark.Runtime.Audio
{
    /// <summary>
    /// 声音分组，管理组内播放实例、并发上限和批量控制
    /// </summary>
    internal class AudioGroup : IAudioGroup
    {
        private readonly AudioSourcePool sourcePool;
        private readonly AudioClipPool clipPool;
        private readonly AudioMixerBinding mixerBinding;
        private readonly float fadeDuration;
        private readonly List<AudioHandle> handles = new List<AudioHandle>();
        private readonly List<AudioHandle> tickHandles = new List<AudioHandle>();

        private float volume = 1f;
        private bool mute;
        private bool masterPaused;

        public EAudioGroup GroupType { get; }

        public float Volume
        {
            get => volume;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(volume, value))
                    return;

                volume = value;
                mixerBinding.SetGroupVolume(GroupType, volume, mute);
            }
        }

        public bool Mute
        {
            get => mute;
            set
            {
                if (mute == value)
                    return;

                mute = value;
                mixerBinding.SetGroupVolume(GroupType, volume, mute);
            }
        }

        public bool IsPaused { get; private set; }

        internal AudioGroup(EAudioGroup groupType, float fadeDuration, AudioSourcePool sourcePool, AudioClipPool clipPool, AudioMixerBinding mixerBinding)
        {
            GroupType = groupType;
            this.fadeDuration = fadeDuration;
            this.sourcePool = sourcePool;
            this.clipPool = clipPool;
            this.mixerBinding = mixerBinding;
            mixerBinding.SetGroupVolume(groupType, volume, mute);
        }

        public void Pause()
        {
            if (IsPaused)
                return;

            IsPaused = true;
            ApplyPause();
        }

        public void Resume()
        {
            if (IsPaused == false)
                return;

            IsPaused = false;
            ApplyPause();
        }

        public void Stop(bool fade = false)
        {
            foreach (var handle in handles.ToArray())
            {
                if (handle.IsValid)
                    handle.Stop(fade);
                else if (fade == false)
                    handle.Dispose();
            }
        }

        internal virtual AudioHandle Play(AudioDefinition definition, Vector3 position, bool fade, float? volume, float? pitch)
        {
            if (CanPlay(definition) == false)
                return AudioHandle.Invalid;

            var parameters = new AudioPlaybackParameters(definition, volume, pitch);
            var handle = new AudioHandle(definition, parameters, position, fade, fadeDuration, sourcePool, clipPool, Remove);
            if (handle.IsDisposed == false)
                handles.Add(handle);
            return handle;

            bool CanPlay(AudioDefinition definition)
            {
                if (IsPaused || masterPaused)
                    return false;

                if (definition.MaxConcurrent == 0)
                    return true;

                var count = 0;
                foreach (var handle in handles)
                {
                    if (handle.Key == definition.Key && handle.IsValid && handle.State != EAudioState.Paused)
                        count++;
                }

                return count < definition.MaxConcurrent;
            }
        }

        internal void SetPaused(bool paused)
        {
            if (masterPaused == paused)
                return;

            masterPaused = paused;
            ApplyPause();
        }

        internal void Tick(float deltaTime)
        {
            tickHandles.AddRange(handles);
            try
            {
                for (var i = tickHandles.Count - 1; i >= 0; i--)
                {
                    tickHandles[i].Tick(deltaTime);
                }
            }
            finally
            {
                tickHandles.Clear();
            }
        }

        private void ApplyPause()
        {
            var paused = IsPaused || masterPaused;
            foreach (var handle in handles.ToArray())
            {
                handle.SetPaused(paused);
            }
        }

        private void Remove(AudioHandle handle)
        {
            handles.Remove(handle);
        }
    }
}
