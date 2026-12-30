using System;

namespace Spark.Runtime.Save
{
    /// <summary>
    /// 槽位信息，只读且不含进度数据
    /// </summary>
    public sealed class SlotInfo
    {
        /// <summary>
        /// 槽位 ID
        /// </summary>
        public string SlotId { get; }

        /// <summary>
        /// 最近一次提交的 ID
        /// </summary>
        public string CommitId { get; }

        /// <summary>
        /// 所属账号 ID
        /// </summary>
        public string AccountId { get; }

        /// <summary>
        /// 业务自定义标签
        /// </summary>
        public string Tag { get; }

        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime CreatedUtc { get; }

        /// <summary>
        /// 最近一次提交时间
        /// </summary>
        public DateTime LastCommitUtc { get; }

        /// <summary>
        /// 进度版本
        /// </summary>
        public int DataVersion { get; }

        internal SlotInfo(string slotId, SlotRecord record)
        {
            var info = record.Info;
            SlotId = slotId;
            CommitId = info.CommitId;
            AccountId = info.AccountId;
            Tag = info.Tag;
            CreatedUtc = info.CreatedUtc;
            LastCommitUtc = info.LastCommitUtc;
            DataVersion = record.Version;
        }
    }
}
