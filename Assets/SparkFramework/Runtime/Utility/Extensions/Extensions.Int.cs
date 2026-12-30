namespace Spark.Runtime.Extensions
{
    /// <summary>
    /// 框架通用扩展方法
    /// </summary>
    public static partial class Extensions
    {
        public static int AddFlags(this int value, int flags)
        {
            return value | flags;
        }

        public static int RemoveFlags(this int value, int flags)
        {
            return value & ~flags;
        }

        public static int ToggleFlags(this int value, int flags)
        {
            return value ^ flags;
        }
    }
}
