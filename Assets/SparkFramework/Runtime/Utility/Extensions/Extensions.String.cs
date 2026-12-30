using System;

namespace Spark.Runtime.Extensions
{
    public static partial class Extensions
    {
        public static bool IsNullOrEmpty(this string str)
        {
            return string.IsNullOrEmpty(str);
        }

        public static bool IsNullOrWhiteSpace(this string str)
        {
            return string.IsNullOrWhiteSpace(str);
        }

        public static bool IsNotNullOrEmpty(this string str)
        {
            return string.IsNullOrEmpty(str) == false;
        }

        public static bool IsNotNullOrWhiteSpace(this string str)
        {
            return string.IsNullOrWhiteSpace(str) == false;
        }

        public static bool ContainsOrdinal(this string str, char c)
        {
            return str.Contains(c, StringComparison.Ordinal);
        }

        public static bool ContainsOrdinalIgnoreCase(this string str, char c)
        {
            return str.Contains(c, StringComparison.OrdinalIgnoreCase);
        }

        public static bool ContainsOrdinal(this string str, string s)
        {
            return str.Contains(s, StringComparison.Ordinal);
        }

        public static bool ContainsOrdinalIgnoreCase(this string str, string s)
        {
            return str.Contains(s, StringComparison.OrdinalIgnoreCase);
        }

        public static int ParseInt(this string str)
        {
            return int.Parse(str);
        }

        public static float ParseFloat(this string str)
        {
            return float.Parse(str);
        }

        public static bool TryParseInt(this string str, out int i)
        {
            return int.TryParse(str, out i);
        }

        public static bool TryParseFloat(this string str, out float f)
        {
            return float.TryParse(str, out f);
        }
    }
}