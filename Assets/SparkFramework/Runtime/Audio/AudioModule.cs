using Spark.Runtime.Core;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using Spark.Runtime.ScriptableObject;
using UnityEngine;

namespace Spark.Runtime.Audio
{
    /// <summary>
    /// 声音模块，按声音目录中的键播放声音，管理五个分组的音量与暂停
    /// </summary>
    internal sealed class AudioModule : Module, IAudioModule, IUnscaledUpdate
    {
        private AudioCatalog catalog;
        private AudioGroup[] groups;
        private AudioClipPool clipPool;
        private AudioSourcePool sourcePool;
        private AudioMixerBinding mixerBinding;
        private AudioListener listener;

        private float volume = 1f;
        private bool mute;
        private bool isPaused;

        public IAudioGroup Music => groups[(int)EAudioGroup.Music];
        public IAudioGroup Ambient => groups[(int)EAudioGroup.Ambient];
        public IAudioGroup Voice => groups[(int)EAudioGroup.Voice];
        public IAudioGroup Sfx => groups[(int)EAudioGroup.Sfx];
        public IAudioGroup UI => groups[(int)EAudioGroup.UI];

        public float Volume
        {
            get => volume;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(volume, value))
                    return;

                volume = value;
                mixerBinding.SetMasterVolume(volume, mute);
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
                mixerBinding.SetMasterVolume(volume, mute);
            }
        }

        public bool IsPaused => isPaused;

        protected override void OnInit()
        {
            var setting = Framework.Settings.Audio;
            catalog = setting.Catalog;
            catalog.Prepare();
            clipPool = new AudioClipPool(setting);
            mixerBinding = new AudioMixerBinding(setting);
            sourcePool = new AudioSourcePool(setting, mixerBinding);
            groups = new[]
            {
                new MusicGroup(setting.FadeDuration, sourcePool, clipPool, mixerBinding),
                new AudioGroup(EAudioGroup.Ambient, setting.FadeDuration, sourcePool, clipPool, mixerBinding),
                new AudioGroup(EAudioGroup.Voice, setting.FadeDuration, sourcePool, clipPool, mixerBinding),
                new AudioGroup(EAudioGroup.Sfx, setting.FadeDuration, sourcePool, clipPool, mixerBinding),
                new AudioGroup(EAudioGroup.UI, setting.FadeDuration, sourcePool, clipPool, mixerBinding),
            };
            mixerBinding.SetMasterVolume(volume, mute);
            this.AsLoopable().Register();
        }

        protected override void OnDispose()
        {
            Stop();
            clipPool.Dispose();
            sourcePool.Dispose();
            this.AsLoopable().Unregister();
        }

        public IAudioHandle Play(string key, bool fade = false, float? volume = null, float? pitch = null)
        {
            return Play(key, false, Vector3.zero, fade, volume, pitch);
        }

        public IAudioHandle Play(string key, Vector3 position, bool fade = false, float? volume = null, float? pitch = null)
        {
            return Play(key, true, position, fade, volume, pitch);
        }

        public void SetListener(AudioListener listener)
        {
            if (this.listener == listener)
                return;

            if (this.listener != null)
                this.listener.enabled = false;

            this.listener = listener;
            if (this.listener != null)
                this.listener.enabled = true;
            Log.Info($"[Spark.Audio]切换声音监听器：{(listener != null ? listener.name : "无")}");
        }

        public void Pause()
        {
            if (isPaused)
                return;

            isPaused = true;
            Log.Info("[Spark.Audio]暂停全部声音");
            foreach (var group in groups)
            {
                group.SetPaused(true);
            }
        }

        public void Resume()
        {
            if (isPaused == false)
                return;

            isPaused = false;
            Log.Info("[Spark.Audio]恢复全部声音");
            foreach (var group in groups)
            {
                group.SetPaused(false);
            }
        }

        public void Stop(bool fade = false)
        {
            Log.Info("[Spark.Audio]停止全部声音");
            foreach (var group in groups)
            {
                group.Stop(fade);
            }
        }

        public void ClearClipCache()
        {
            Log.Info("[Spark.Audio]清理声音片段缓存");
            clipPool.ClearUnused();
        }

        private AudioHandle Play(string key, bool is3D, Vector3 position, bool fade, float? volume, float? pitch)
        {
            var definition = catalog.Get(key);
            if (definition == null)
                return AudioHandle.Invalid;

            if (definition.Is3D != is3D)
            {
                Log.Error($"[Spark.Audio]声音空间模式与播放入口不匹配：{key}", catalog);
                return AudioHandle.Invalid;
            }

            var group = groups[(int)definition.Group];
            if (definition.Group is EAudioGroup.Sfx or EAudioGroup.UI)
            {
                if (definition.Loop == false && (mute || group.Mute))
                    return AudioHandle.Invalid;
            }

            return group.Play(definition, position, fade, volume, pitch);
        }

        void IUnscaledUpdate.OnUnscaledUpdate(float deltaTime)
        {
            foreach (var group in groups)
            {
                group.Tick(deltaTime);
            }
        }
    }
}