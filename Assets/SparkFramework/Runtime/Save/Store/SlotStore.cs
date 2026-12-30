using System.Collections.Generic;

namespace Spark.Runtime.Save
{
    /// <summary>
    /// 槽位存储，按平台选择实现
    /// </summary>
    internal abstract class SlotStore
    {
        internal static SlotStore Create()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new WebGLSlotStore();
#else
            return new NativeSlotStore();
#endif
        }

        internal abstract IReadOnlyList<string> GetSlotIds();
        internal abstract byte[] Read(string slotId);
        internal abstract void Delete(string slotId);
        internal abstract void Commit(string slotId, byte[] record, bool overwrite);
    }
}
