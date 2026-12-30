using System;

namespace Spark.Runtime.Utility
{
    /// <summary>
    /// 按泛型缓存类型是否标记了指定特性
    /// </summary>
    public static class IsDefinedCache<T, A> where A : Attribute
    {
        public static readonly bool IsDefined = Attribute.IsDefined(typeof(T), typeof(A), false);
        public static readonly bool IsDefinedInherit = Attribute.IsDefined(typeof(T), typeof(A), true);
    }
}