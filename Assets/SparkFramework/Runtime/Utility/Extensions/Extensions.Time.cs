using System;

namespace Spark.Runtime.Extensions
{
    public static partial class Extensions
    {
        public static bool IsSameDay(this DateTime dateTime1, DateTime dateTime2)
        {
            return dateTime1.Date == dateTime2.Date;
        }

        public static long ToUnixTimeMilliseconds(this DateTime dateTime)
        {
            if (dateTime.Kind == DateTimeKind.Unspecified)
                throw new ArgumentException("[Spark.Utility]DateTime.Kind 未指定", nameof(dateTime));

            return new DateTimeOffset(dateTime).ToUnixTimeMilliseconds();
        }

        public static long ToUnixTimeSeconds(this DateTime dateTime)
        {
            if (dateTime.Kind == DateTimeKind.Unspecified)
                throw new ArgumentException("[Spark.Utility]DateTime.Kind 未指定", nameof(dateTime));

            return new DateTimeOffset(dateTime).ToUnixTimeSeconds();
        }

        public static DateTime ToUtcDateTime(this long timestamp)
        {
            return DateTimeOffset.FromUnixTimeMilliseconds(timestamp).UtcDateTime;
        }

        public static DateTime ToLocalDateTime(this long timestamp)
        {
            return DateTimeOffset.FromUnixTimeMilliseconds(timestamp).LocalDateTime;
        }

        public static DateTime UnixSecondsToUtcDateTime(this long timestamp)
        {
            return DateTimeOffset.FromUnixTimeSeconds(timestamp).UtcDateTime;
        }

        public static DateTime UnixSecondsToLocalDateTime(this long timestamp)
        {
            return DateTimeOffset.FromUnixTimeSeconds(timestamp).LocalDateTime;
        }
    }
}