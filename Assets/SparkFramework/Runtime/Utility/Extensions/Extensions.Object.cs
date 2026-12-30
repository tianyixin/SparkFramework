using System;
using Object = UnityEngine.Object;

namespace Spark.Runtime.Extensions
{
    public static partial class Extensions
    {
        public static T CheckNull<T>(this T obj) where T : Object
        {
            return IsNull(obj) ? null : obj;
        }

        public static bool IsNull<T>(this T obj) where T : class
        {
            if (obj is Object unityObj)
            {
                return unityObj == null;
            }

            return obj == null;
        }

        public static T AsT<T>(this object obj) where T : class
        {
            return obj as T;
        }

        public static T CastT<T>(this object obj) where T : class
        {
            return (T)obj;
        }

        public static T GetTarget<T>(this WeakReference<T> weakRef) where T : class
        {
            return weakRef.TryGetTarget(out var target) ? target : null;
        }
    }
}