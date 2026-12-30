namespace Spark.Runtime.Save
{
    /// <summary>
    /// 默认槽位，无需槽位 ID 即可保存当前进度
    /// </summary>
    public sealed class DefaultSlot
    {
        private readonly SaveModule module;

        /// <summary>
        /// 槽位信息，保存后更新
        /// </summary>
        public SlotInfo Info { get; private set; }

        internal DefaultSlot(SaveModule module, SlotInfo info)
        {
            this.module = module;
            Info = info;
        }

        /// <summary>
        /// 覆盖保存进度
        /// </summary>
        public void Save<TData>(TData data)
        {
            Info = module.Save(Info.SlotId, data);
        }

        internal void Refresh(SlotInfo info)
        {
            Info = info;
        }
    }
}
