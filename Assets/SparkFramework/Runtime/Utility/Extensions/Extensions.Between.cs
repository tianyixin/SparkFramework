using System;

namespace Spark.Runtime.Extensions
{
    public static partial class Extensions
    {
        public static bool Between<T>(this T value, T min, T max) where T : IComparable<T>
        {
            return value.CompareTo(min) > 0 && value.CompareTo(max) < 0;
        }

        public static bool BetweenInclude<T>(this T value, T min, T max) where T : IComparable<T>
        {
            return value.CompareTo(min) >= 0 && value.CompareTo(max) <= 0;
        }

        public static bool BetweenDay(this DateTime dateTime, DateTime min, DateTime max)
        {
            return dateTime.Date > min.Date && dateTime.Date < max.Date;
        }

        public static bool BetweenDayInclude(this DateTime dateTime, DateTime min, DateTime max)
        {
            return dateTime.Date >= min.Date && dateTime.Date <= max.Date;
        }
    }
}