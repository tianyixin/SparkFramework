using System;
using System.Collections.Generic;
using MemoryPack;
using Spark.Runtime.Save;

namespace Spark.Runtime.Setting
{
    /// <summary>
    /// 设置的键值集合
    /// </summary>
    [MemoryPackable(GenerateType.VersionTolerant)]
    public sealed partial class Settings
    {
        private readonly Dictionary<string, object> values = new Dictionary<string, object>(StringComparer.Ordinal);

        internal IReadOnlyDictionary<string, object> Values => values;

        [MemoryPackInclude, MemoryPackOrder(0)]
        private SettingsRecord StoredValues
        {
            get => SettingsRecord.FromSettings(this);
            set
            {
                values.Clear();
                value.CopyTo(this);
            }
        }

        public int GetInt(string key)
        {
            return GetInt(key, 0);
        }

        public int GetInt(string key, int defaultValue)
        {
            return GetValue(key, defaultValue);
        }

        public float GetFloat(string key)
        {
            return GetFloat(key, 0f);
        }

        public float GetFloat(string key, float defaultValue)
        {
            return GetValue(key, defaultValue);
        }

        public string GetString(string key)
        {
            return GetString(key, "");
        }

        public string GetString(string key, string defaultValue)
        {
            return GetValue(key, defaultValue);
        }

        public void SetInt(string key, int value, bool force = false)
        {
            SetValue(key, value, force);
        }

        public void SetFloat(string key, float value, bool force = false)
        {
            SetValue(key, value, force);
        }

        public void SetString(string key, string value, bool force = false)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value), "[Spark.Setting]设置的字符串值不能为 null");

            SetValue(key, value, force);
        }

        public bool HasKey(string key)
        {
            return values.ContainsKey(key);
        }

        public void DeleteKey(string key)
        {
            values.Remove(key);
        }

        public void DeleteAll()
        {
            values.Clear();
        }

        private T GetValue<T>(string key, T defaultValue)
        {
            return values.TryGetValue(key, out var value) && value is T typedValue ? typedValue : defaultValue;
        }

        private void SetValue<T>(string key, T value, bool force)
        {
            if (force == false && values.TryGetValue(key, out var previous) && previous is not T)
                throw new InvalidOperationException($"[Spark.Setting]设置值类型不匹配：{key}");

            values[key] = value;
        }
    }
}
