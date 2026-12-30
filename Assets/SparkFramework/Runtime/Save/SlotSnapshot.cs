namespace Spark.Runtime.Save
{
    /// <summary>
    /// 槽位在读取时刻的快照
    /// </summary>
    public sealed class SlotSnapshot
    {
        private readonly SaveModule module;
        private readonly SlotRecord record;

        /// <summary>
        /// 槽位信息
        /// </summary>
        public SlotInfo Info { get; }

        /// <summary>
        /// 是否已保存过进度
        /// </summary>
        public bool HasData => record.Data != null;

        internal SlotSnapshot(SaveModule module, string slotId, SlotRecord record)
        {
            this.module = module;
            this.record = record;
            Info = new SlotInfo(slotId, record);
        }

        /// <summary>
        /// 读取进度，旧版本进度会先迁移到当前版本
        /// </summary>
        public T LoadData<T>()
        {
            return module.LoadData<T>(record);
        }
    }
}
