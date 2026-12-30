using System;

namespace Spark.Runtime.Extensions
{
    public static partial class Extensions
    {
        public static T ParseEnum<T>(this string str) where T : unmanaged, Enum
        {
            return Enum.Parse<T>(str);
        }

        public static bool TryParseEnum<T>(this string str, out T result) where T : unmanaged, Enum
        {
            return Enum.TryParse(str, out result);
        }

        public static T AddFlags<T>(this T value, T flags) where T : unmanaged, Enum
        {
            return (T)Enum.ToObject(typeof(T), ToUInt64Bits(value) | ToUInt64Bits(flags));
        }

        public static T RemoveFlags<T>(this T value, T flags) where T : unmanaged, Enum
        {
            return (T)Enum.ToObject(typeof(T), ToUInt64Bits(value) & ~ToUInt64Bits(flags));
        }

        public static T ToggleFlags<T>(this T value, T flags) where T : unmanaged, Enum
        {
            return (T)Enum.ToObject(typeof(T), ToUInt64Bits(value) ^ ToUInt64Bits(flags));
        }

        private static ulong ToUInt64Bits<T>(T value) where T : unmanaged, Enum
        {
            switch (Type.GetTypeCode(Enum.GetUnderlyingType(typeof(T))))
            {
                case TypeCode.SByte:
                case TypeCode.Int16:
                case TypeCode.Int32:
                case TypeCode.Int64:
                    return unchecked((ulong)Convert.ToInt64(value));
                default:
                    return Convert.ToUInt64(value);
            }
        }
    }
}