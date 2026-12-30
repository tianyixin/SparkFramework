using System;
using System.Collections.Generic;
using System.IO;
using Spark.Runtime.Core;

namespace Spark.Runtime.Save
{
    /// <summary>
    /// 以 PlayerPrefs 保存槽位
    /// </summary>
    internal sealed class WebGLSlotStore : SlotStore
    {
        internal override IReadOnlyList<string> GetSlotIds()
        {
            var record = PlayerPrefsRecords.Read(Framework.Settings.Save.SlotIndexPrefsKey);
            if (record == null)
                return Array.Empty<string>();

            return SaveRecordCodec.Decode<SlotIndexRecord>(record).SlotIds;
        }

        internal override byte[] Read(string slotId)
        {
            return PlayerPrefsRecords.Read(GetSlotKey(slotId)) ?? throw new FileNotFoundException($"[Spark.Save]槽位不存在：{slotId}");
        }

        internal override void Delete(string slotId)
        {
            var slotIds = new List<string>(GetSlotIds());
            slotIds.Remove(slotId);
            CommitSlots(GetSlotKey(slotId), null, slotIds);
        }

        internal override void Commit(string slotId, byte[] record, bool overwrite)
        {
            var key = GetSlotKey(slotId);
            if (overwrite)
            {
                PlayerPrefsRecords.Commit((key, record));
                return;
            }

            var slotIds = new List<string>(GetSlotIds()) { slotId };
            CommitSlots(key, record, slotIds);
        }

        private static void CommitSlots(string key, byte[] record, List<string> slotIds)
        {
            var index = SaveRecordCodec.Encode(new SlotIndexRecord { SlotIds = slotIds.ToArray() });
            PlayerPrefsRecords.Commit((key, record), (Framework.Settings.Save.SlotIndexPrefsKey, index));
        }

        private static string GetSlotKey(string slotId)
        {
            return Framework.Settings.Save.SlotPrefsKeyPrefix + slotId;
        }
    }
}
