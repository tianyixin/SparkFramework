using Spark.Runtime.ScriptableObject;
using UnityEngine;

namespace Spark.Runtime.Audio
{
    /// <summary>
    /// 音乐分组，播放同一首时复用当前播放
    /// </summary>
    internal sealed class MusicGroup : AudioGroup
    {
        private AudioHandle current;

        internal MusicGroup(float fadeDuration, AudioSourcePool sourcePool, AudioClipPool clipPool, AudioMixerBinding mixerBinding)
            : base(EAudioGroup.Music, fadeDuration, sourcePool, clipPool, mixerBinding)
        {
        }

        internal override AudioHandle Play(AudioDefinition definition, Vector3 position, bool fade, float? volume, float? pitch)
        {
            if (current != null && current.IsValid && current.Key == definition.Key)
                return current;

            var previous = current;
            var next = base.Play(definition, position, fade, volume, pitch);
            if (next == AudioHandle.Invalid)
                return next;

            current = next;
            if (previous != null && previous.IsValid)
                previous.Stop(fade);

            return next;
        }
    }
}
