using System;
using System.Collections.Generic;

namespace Spark.Runtime.Save
{
    /// <summary>
    /// 存档模块，按槽位保存进度并在版本升级时迁移
    /// </summary>
    public interface ISaveModule
    {
        /// <summary>
        /// 默认槽位，未设置时为 null
        /// </summary>
        DefaultSlot Default { get; }

        /// <summary>
        /// 设置当前进度版本
        /// </summary>
        void SetVersion(int version = 1);

        /// <summary>
        /// 注册从指定版本迁移到当前版本的转换
        /// </summary>
        void RegisterMigration<TOld, TData>(int sourceVersion, Func<TOld, TData> migrate);

        /// <summary>
        /// 设置默认槽位
        /// </summary>
        void SetDefault(string slotId);

        /// <summary>
        /// 获取全部可读取的槽位
        /// </summary>
        IReadOnlyList<SlotInfo> GetSlots();

        /// <summary>
        /// 读取槽位快照
        /// </summary>
        bool TryLoadSlot(string slotId, out SlotSnapshot snapshot);

        /// <summary>
        /// 为账号创建空槽位
        /// </summary>
        SlotInfo Create(string accountId, string tag = null);

        /// <summary>
        /// 覆盖保存槽位进度，槽位版本高于当前版本时抛出异常
        /// </summary>
        SlotInfo Save<TData>(string slotId, TData data);

        /// <summary>
        /// 为账号创建槽位并保存进度
        /// </summary>
        SlotInfo Save<TData>(string accountId, string tag, TData data);

        /// <summary>
        /// 删除槽位
        /// </summary>
        void DeleteSlot(string slotId);
    }
}
