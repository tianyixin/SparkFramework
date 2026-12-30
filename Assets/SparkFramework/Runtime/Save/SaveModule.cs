using System;
using System.Collections.Generic;
using Spark.Runtime.Core;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using UnityEngine;

namespace Spark.Runtime.Save
{
    /// <summary>
    /// 存档模块，按平台读写槽位，负责进度的编码、按配置加密与版本迁移
    /// </summary>
    internal sealed class SaveModule : Module, ISaveModule
    {
        private readonly Dictionary<int, Func<byte[], object>> migrations = new Dictionary<int, Func<byte[], object>>();

        private int version = 1;
        private SlotStore store;

        public DefaultSlot Default { get; private set; }

        protected override void OnInit()
        {
            store = SlotStore.Create();
        }

        protected override void OnDispose()
        {
            Default = null;
        }

        public void SetVersion(int version = 1)
        {
            if (version <= 0)
                throw new ArgumentOutOfRangeException(nameof(version), "[Spark.Save]进度版本必须大于 0");

            this.version = version;
            Log.Info($"[Spark.Save]设置进度版本：{version}");
        }

        public void RegisterMigration<TOld, TData>(int sourceVersion, Func<TOld, TData> migrate)
        {
            migrations.Add(sourceVersion, data => migrate.Invoke(SaveRecordCodec.DecodeData<TOld>(data)));
        }

        public void SetDefault(string slotId)
        {
            var record = ReadSlot(slotId);
            Default = new DefaultSlot(this, new SlotInfo(slotId, record));
            Log.Info($"[Spark.Save]设置默认槽位：{slotId}");
        }

        public IReadOnlyList<SlotInfo> GetSlots()
        {
            var slotIds = store.GetSlotIds();
            var slots = new List<SlotInfo>(slotIds.Count);
            foreach (var slotId in slotIds)
            {
                if (TryReadSlot(slotId, out var record))
                    slots.Add(new SlotInfo(slotId, record));
            }

            return slots;
        }

        public bool TryLoadSlot(string slotId, out SlotSnapshot snapshot)
        {
            snapshot = TryReadSlot(slotId, out var record) ? new SlotSnapshot(this, slotId, record) : null;
            return snapshot != null;
        }

        public SlotInfo Create(string accountId, string tag = null)
        {
            return CreateSlot(accountId, tag, new SlotRecord());
        }

        public SlotInfo Save<TData>(string slotId, TData data)
        {
            var record = ReadSlot(slotId);
            if (record.Version > version)
                throw new NotSupportedException($"[Spark.Save]槽位进度版本 {record.Version} 高于当前版本 {version}，无法覆盖");

            record.Data = SaveRecordCodec.EncodeData(data);
            record.Version = version;
            record.Info.CommitId = Guid.NewGuid().ToString("N");
            record.Info.LastCommitUtc = DateTime.UtcNow;

            var info = CommitSlot(slotId, record, overwrite: true);
            Log.Info($"[Spark.Save]保存槽位：{slotId}");
            if (Default?.Info.SlotId == slotId)
                Default.Refresh(info);

            return info;
        }

        public SlotInfo Save<TData>(string accountId, string tag, TData data)
        {
            var record = new SlotRecord
            {
                Data = SaveRecordCodec.EncodeData(data),
                Version = version,
            };
            return CreateSlot(accountId, tag, record);
        }

        public void DeleteSlot(string slotId)
        {
            store.Delete(slotId);
            Log.Info($"[Spark.Save]删除槽位：{slotId}");
            if (Default?.Info.SlotId == slotId)
                Default = null;
        }

        internal T LoadData<T>(SlotRecord record)
        {
            if (record.Data == null)
                return default;

            if (record.Version == version)
                return SaveRecordCodec.DecodeData<T>(record.Data);
            if (record.Version < version && migrations.TryGetValue(record.Version, out var migrate))
            {
                Log.Info($"[Spark.Save]进度迁移：v{record.Version} -> v{version}");
                return (T)migrate.Invoke(record.Data);
            }

            throw new NotSupportedException($"[Spark.Save]不支持读取版本 {record.Version} 的进度，当前版本为 {version}");
        }

        private SlotInfo CreateSlot(string accountId, string tag, SlotRecord record)
        {
            if (accountId.IsNullOrEmpty())
                throw new ArgumentNullException(nameof(accountId), "[Spark.Save]账号 ID 为空");

            var slotId = Guid.NewGuid().ToString("N");
            var now = DateTime.UtcNow;
            record.Info = new SlotRecordInfo
            {
                CommitId = Guid.NewGuid().ToString("N"),
                AccountId = accountId,
                Tag = tag,
                CreatedUtc = now,
                LastCommitUtc = now,
            };
            var info = CommitSlot(slotId, record, overwrite: false);
            Log.Info($"[Spark.Save]创建槽位：{slotId}");
            return info;
        }

        private SlotInfo CommitSlot(string slotId, SlotRecord record, bool overwrite)
        {
            store.Commit(slotId, SaveRecordCodec.Encode(record), overwrite);
            return new SlotInfo(slotId, record);
        }

        private SlotRecord ReadSlot(string slotId)
        {
            return SaveRecordCodec.Decode<SlotRecord>(store.Read(slotId));
        }

        private bool TryReadSlot(string slotId, out SlotRecord record)
        {
            try
            {
                record = ReadSlot(slotId);
                return true;
            }
            catch (Exception exception)
            {
                Log.Exception(exception);
            }

            record = null;
            return false;
        }
    }
}
