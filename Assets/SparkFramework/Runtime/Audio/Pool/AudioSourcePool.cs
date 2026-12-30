using Spark.Runtime.Asset;
using Spark.Runtime.Core;
using Spark.Runtime.Pool;
using Spark.Runtime.ScriptableObject;
using UnityEngine;
using AudioSettings = Spark.Runtime.ScriptableObject.AudioSettings;

namespace Spark.Runtime.Audio
{
    /// <summary>
    /// AudioSource 池，租借时应用播放参数，归还时清理
    /// </summary>
    internal sealed class AudioSourcePool : DisposableObject
    {
        private readonly IGameObjectPoolHandle pool;
        private readonly AudioMixerBinding mixerBinding;

        internal AudioSourcePool(AudioSettings setting, AudioMixerBinding mixerBinding)
        {
            this.mixerBinding = mixerBinding;
            var gameObjectPools = Framework.Get<IGameObjectPools>();
            var poolConfig = setting.SourcePrefab.GetComponent<PrefabPoolConfig>();
            pool = gameObjectPools.Create(new GameObjectTemplate(setting.SourcePrefab, false), poolConfig, ResetSource);
        }

        internal AudioSource Rent(AudioDefinition definition, AudioClip clip, Vector3 position, float volume, float pitch)
        {
            var source = pool.Rent(Framework.Instance.transform).GetComponent<AudioSource>();
            source.clip = clip;
            source.outputAudioMixerGroup = mixerBinding.GetGroup(definition.Group);
            source.loop = definition.Loop;
            source.volume = volume;
            source.pitch = pitch;
            source.mute = false;
            if (definition.Is3D)
            {
                source.spatialBlend = 1f;
                source.minDistance = definition.SpatialSettings.MinDistance;
                source.maxDistance = definition.SpatialSettings.MaxDistance;
                source.rolloffMode = definition.SpatialSettings.RolloffMode == EAudioRolloffMode.Linear ? AudioRolloffMode.Linear : AudioRolloffMode.Logarithmic;
                source.transform.position = position;
            }
            else
            {
                source.spatialBlend = 0f;
                source.minDistance = 1f;
                source.maxDistance = 500f;
                source.transform.position = Vector3.zero;
            }

            return source;
        }

        internal void Return(AudioSource source)
        {
            pool.Return(source.gameObject);
        }

        protected override void OnDispose()
        {
            pool.Dispose();
        }

        private static void ResetSource(GameObject instance)
        {
            var source = instance.GetComponent<AudioSource>();
            source.Stop();
            source.clip = null;
            source.outputAudioMixerGroup = null;
            source.transform.position = Vector3.zero;
        }
    }
}
