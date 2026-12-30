using Spark.Runtime.Asset;
using Spark.Runtime.ScriptableObject;
using UnityEngine;

namespace Spark.Runtime.Audio
{
    /// <summary>
    /// 一次播放选定的片段和初始参数
    /// </summary>
    internal readonly struct AudioPlaybackParameters
    {
        internal AssetReference<AudioClip> Clip { get; }
        internal float Volume { get; }
        internal float Pitch { get; }

        internal AudioPlaybackParameters(AudioDefinition definition, float? volume = null, float? pitch = null)
        {
            var clips = definition.Clips;
            Clip = clips.Count > 1 ? clips[Random.Range(0, clips.Count)] : clips[0];
            Volume = volume.HasValue ? Mathf.Clamp01(volume.Value) : definition.RandomVolume ? Random.Range(definition.MinVolume, definition.MaxVolume) : definition.Volume;
            Pitch = pitch.HasValue ? Mathf.Clamp(pitch.Value, 0f, 2f) : definition.RandomPitch ? Random.Range(definition.MinPitch, definition.MaxPitch) : definition.Pitch;
        }
    }
}
