using System;
using System.Collections.Generic;
using System.Linq;

namespace Spark.Runtime.Utility
{
    /// <summary>
    /// 按类型缓存特性查询结果
    /// </summary>
    public static class AttributesCache
    {
        private static readonly object locker = new object();
        private static readonly Dictionary<(Type, Type, bool), IReadOnlyList<Attribute>> attributeCaches = new Dictionary<(Type, Type, bool), IReadOnlyList<Attribute>>(32);

        public static Attribute CustomAttribute(Type type, Type attributeType, bool inherit = false)
        {
            var attributes = CustomAttributes(type, attributeType, inherit);
            return attributes.Count == 0 ? null : attributes[0];
        }

        public static IReadOnlyList<Attribute> CustomAttributes(Type type, Type attributeType, bool inherit = false)
        {
            lock (locker)
            {
                if (attributeCaches.TryGetValue((type, attributeType, inherit), out var attributes) == false)
                {
                    attributes = Array.AsReadOnly(Attribute.GetCustomAttributes(type, attributeType, inherit));
                    attributeCaches.Add((type, attributeType, inherit), attributes);
                }

                return attributes;
            }
        }

        public static T CustomAttribute<T>(Type type, bool inherit = false) where T : Attribute
        {
            return CustomAttribute(type, typeof(T), inherit) as T;
        }

        public static IReadOnlyList<T> CustomAttributes<T>(Type type, bool inherit = false) where T : Attribute
        {
            return Array.AsReadOnly(CustomAttributes(type, typeof(T), inherit).Cast<T>().ToArray());
        }
    }

    /// <summary>
    /// 按泛型缓存类型上的指定特性
    /// </summary>
    public static class AttributesCache<T, A> where A : Attribute
    {
        public static readonly A CustomAttribute = AttributesCache.CustomAttribute<A>(typeof(T));
        public static readonly IReadOnlyList<A> CustomAttributes = AttributesCache.CustomAttributes<A>(typeof(T));
    }
}