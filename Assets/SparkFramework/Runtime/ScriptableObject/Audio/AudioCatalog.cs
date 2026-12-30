using System;
using System.Collections.Generic;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using UnityEngine;

namespace Spark.Runtime.ScriptableObject
{
    /// <summary>
    /// 声音目录，按键查找声音定义
    /// </summary>
    [CreateAssetMenu(menuName = "Spark/Audio/Catalog", fileName = "AudioCatalog")]
    public sealed class AudioCatalog : UnityEngine.ScriptableObject
    {
        [SerializeField] private AudioDefinition[] definitions = Array.Empty<AudioDefinition>();

        private Dictionary<string, AudioDefinition> audioDict;

        /// <summary>
        /// 按键查找声音定义，不存在时为 null
        /// </summary>
        public AudioDefinition Get(string key)
        {
            audioDict ??= BuildDict();

            if (key.IsNullOrEmpty() == false && audioDict.TryGetValue(key, out var definition))
                return definition;

            Log.Error($"[Spark.Audio]声音 Key 不存在：{key}");
            return null;
        }

        internal void Prepare()
        {
            audioDict = BuildDict();
        }

        private Dictionary<string, AudioDefinition> BuildDict()
        {
            var dict = new Dictionary<string, AudioDefinition>(definitions.Length, StringComparer.Ordinal);
            foreach (var item in definitions)
            {
                if (item.Validate() == false)
                    continue;

                if (dict.TryAdd(item.Key, item) == false)
                    Log.Error($"[Spark.Audio]声音 Key 重复：{item.Key}");
            }

            return dict;
        }

        private void OnValidate()
        {
            audioDict = null;
        }
    }
}