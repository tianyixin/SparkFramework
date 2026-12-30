using System;
using System.Buffers;
using System.Collections.Generic;

namespace Spark.Runtime.Extensions
{
    public static partial class Extensions
    {
        public static void AddRange<T>(this HashSet<T> hashSet, IEnumerable<T> list)
        {
            foreach (var t in list)
            {
                hashSet.Add(t);
            }
        }

        public static int IndexOf<T>(this IReadOnlyList<T> list, T t)
        {
            if (list is IList<T> ilist)
                return ilist.IndexOf(t);

            for (var i = 0; i < list.Count; i++)
            {
                if (EqualityComparer<T>.Default.Equals(list[i], t))
                    return i;
            }

            return -1;
        }

        public static void ReturnAndClear<T>(this ArrayPool<T> pool, T[] array, int index, int length)
        {
            if (array == null || array.Length == 0)
                throw new ArgumentException("[Spark.Utility]数组为空");

            Array.Clear(array, index, length);
            pool.Return(array);
        }
    }
}