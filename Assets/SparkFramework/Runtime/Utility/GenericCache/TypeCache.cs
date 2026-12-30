using System;
using System.Collections.Generic;
using Spark.Runtime.Extensions;

namespace Spark.Runtime.Utility
{
    /// <summary>
    /// 按泛型缓存类型的常用元数据
    /// </summary>
    public static class TypeCache<T>
    {
        public static readonly Type Type = typeof(T);
        public static readonly bool IsSealed = typeof(T).IsSealed;
        public static readonly int HashCode = typeof(T).GetHashCode();
        public static readonly string NiceName = typeof(T).NiceName();
        public static readonly string NiceFullName = typeof(T).NiceFullName();

        private static IReadOnlyList<Attribute> allAttributes;

        public static A CustomAttribute<A>() where A : Attribute => AttributesCache<T, A>.CustomAttribute;

        public static IReadOnlyList<A> CustomAttributes<A>() where A : Attribute => AttributesCache<T, A>.CustomAttributes;

        public static IReadOnlyList<Attribute> AllAttributes => allAttributes ??= Array.AsReadOnly(Attribute.GetCustomAttributes(Type));

        public static bool IsDefined<A>(bool inherit = false) where A : Attribute => inherit ? IsDefinedCache<T, A>.IsDefinedInherit : IsDefinedCache<T, A>.IsDefined;

        public static bool IsAssignableTo<TTarget>() => IsAssignableFromCache<TTarget, T>.IsAssignableFrom;

        public static bool IsAssignableFrom<TSource>() => IsAssignableFromCache<T, TSource>.IsAssignableFrom;
    }
}