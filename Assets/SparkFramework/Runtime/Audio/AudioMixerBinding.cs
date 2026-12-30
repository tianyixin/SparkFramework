using Spark.Runtime.Logger;
using UnityEngine;
using UnityEngine.Audio;
using AudioSettings = Spark.Runtime.ScriptableObject.AudioSettings;

namespace Spark.Runtime.Audio
{
    /// <summary>
    /// 将分组音量同步到 AudioMixer
    /// </summary>
    internal sealed class AudioMixerBinding
    {
        private const float MinDecibels = -80f;
        private const string MasterVolumeParameter = "MasterVolume";
        private const string MusicVolumeParameter = "MusicVolume";
        private const string AmbientVolumeParameter = "AmbientVolume";
        private const string VoiceVolumeParameter = "VoiceVolume";
        private const string SfxVolumeParameter = "SfxVolume";
        private const string UIVolumeParameter = "UIVolume";

        private readonly AudioMixer mixer;
        private readonly (AudioMixerGroup Group, string VolumeParameter)[] bindings;

        internal AudioMixerBinding(AudioSettings setting)
        {
            mixer = setting.Mixer;
            bindings = new[]
            {
                (setting.MusicGroup, MusicVolumeParameter),
                (setting.AmbientGroup, AmbientVolumeParameter),
                (setting.VoiceGroup, VoiceVolumeParameter),
                (setting.SfxGroup, SfxVolumeParameter),
                (setting.UIGroup, UIVolumeParameter),
            };
        }

        internal AudioMixerGroup GetGroup(EAudioGroup group)
        {
            return bindings[(int)group].Group;
        }

        internal void SetMasterVolume(float volume, bool mute)
        {
            SetVolume(MasterVolumeParameter, volume, mute);
        }

        internal void SetGroupVolume(EAudioGroup group, float volume, bool mute)
        {
            SetVolume(bindings[(int)group].VolumeParameter, volume, mute);
        }

        private void SetVolume(string parameter, float volume, bool mute)
        {
            volume = Mathf.Clamp01(volume);
            var decibels = mute || volume == 0f ? MinDecibels : Mathf.Max(MinDecibels, 20f * Mathf.Log10(volume));
            if (mixer.SetFloat(parameter, decibels) == false)
                Log.Error($"[Spark.Audio]设置混音参数失败：{parameter}", mixer);
        }
    }
}
