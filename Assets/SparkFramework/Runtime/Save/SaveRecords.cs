using System;
using System.Collections.Generic;
using MemoryPack;
using Spark.Runtime.Setting;

namespace Spark.Runtime.Save
{
    /// <summary>
    /// 槽位的存储记录，包含提交信息、进度数据和版本
    /// </summary>
    [MemoryPackable(GenerateType.VersionTolerant)]
    internal sealed partial class SlotRecord
    {
        [MemoryPackOrder(0)]
        public SlotRecordInfo Info { get; set; }

        [MemoryPackOrder(1)]
        public byte[] Data { get; set; }

        [MemoryPackOrder(2)]
        public int Version { get; set; }
    }

    /// <summary>
    /// 槽位存储记录中的提交信息
    /// </summary>
    [MemoryPackable(GenerateType.VersionTolerant)]
    internal sealed partial class SlotRecordInfo
    {
        [MemoryPackOrder(0)]
        public string CommitId { get; set; }

        [MemoryPackOrder(1)]
        public string AccountId { get; set; }

        [MemoryPackOrder(2)]
        public string Tag { get; set; }

        [MemoryPackOrder(3)]
        public DateTime CreatedUtc { get; set; }

        [MemoryPackOrder(4)]
        public DateTime LastCommitUtc { get; set; }
    }

    /// <summary>
    /// 设置的存储记录，按值类型分别保存键值
    /// </summary>
    [MemoryPackable(GenerateType.VersionTolerant)]
    internal sealed partial class SettingsRecord
    {
        [MemoryPackOrder(0)]
        public Dictionary<string, int> Integers { get; set; } = new Dictionary<string, int>(StringComparer.Ordinal);

        [MemoryPackOrder(1)]
        public Dictionary<string, float> Floats { get; set; } = new Dictionary<string, float>(StringComparer.Ordinal);

        [MemoryPackOrder(2)]
        public Dictionary<string, string> Strings { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        internal static SettingsRecord FromSettings(Settings settings)
        {
            var record = new SettingsRecord();
            foreach (var pair in settings.Values)
            {
                switch (pair.Value)
                {
                    case int integer:
                        record.Integers.Add(pair.Key, integer);
                        break;
                    case float floatValue:
                        record.Floats.Add(pair.Key, floatValue);
                        break;
                    case string text:
                        record.Strings.Add(pair.Key, text);
                        break;
                    default:
                        throw new InvalidOperationException($"[Spark.Save]设置值类型无效：{pair.Key}");
                }
            }

            return record;
        }

        internal Settings ToSettings()
        {
            var settings = new Settings();
            CopyTo(settings);
            return settings;
        }

        internal void CopyTo(Settings settings)
        {
            foreach (var pair in Integers)
            {
                settings.SetInt(pair.Key, pair.Value);
            }
            foreach (var pair in Floats)
            {
                settings.SetFloat(pair.Key, pair.Value);
            }
            foreach (var pair in Strings)
            {
                settings.SetString(pair.Key, pair.Value);
            }
        }
    }

    /// <summary>
    /// WebGL 槽位索引记录
    /// </summary>
    [MemoryPackable(GenerateType.VersionTolerant)]
    internal sealed partial class SlotIndexRecord
    {
        [MemoryPackOrder(0)]
        public string[] SlotIds { get; set; } = Array.Empty<string>();
    }
}
