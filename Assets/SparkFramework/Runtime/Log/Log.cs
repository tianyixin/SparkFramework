using System;
using System.Diagnostics;
using UnityEngine;

namespace Spark.Runtime.Logger
{
    /// <summary>
    /// 统一日志打印入口
    /// </summary>
    public static class Log
    {
        private const string SPARK_LOG = "SPARK_LOG";
        private const string SPARK_LOG_DEBUG = "SPARK_LOG_DEBUG";

        private const string DebugTag = "[Debug]";
        private const string InfoTag = "[Info]";
        private const string WarningTag = "[Warning]";
        private const string ErrorTag = "[Error]";

        [HideInCallstack]
        [Conditional("UNITY_EDITOR"), Conditional(SPARK_LOG_DEBUG)]
        public static void Debug(string message)
        {
            UnityEngine.Debug.Log($"{DebugTag}{message}");
        }

        [HideInCallstack]
        [Conditional("UNITY_EDITOR"), Conditional(SPARK_LOG_DEBUG)]
        public static void Debug(string message, UnityEngine.Object context)
        {
            UnityEngine.Debug.Log($"{DebugTag}{message}", context);
        }

        [HideInCallstack]
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD"), Conditional(SPARK_LOG), Conditional(SPARK_LOG_DEBUG)]
        public static void Info(string message)
        {
            UnityEngine.Debug.Log($"{InfoTag}{message}");
        }

        [HideInCallstack]
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD"), Conditional(SPARK_LOG), Conditional(SPARK_LOG_DEBUG)]
        public static void Info(string message, UnityEngine.Object context)
        {
            UnityEngine.Debug.Log($"{InfoTag}{message}", context);
        }

        [HideInCallstack]
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD"), Conditional(SPARK_LOG), Conditional(SPARK_LOG_DEBUG)]
        public static void Warning(string message)
        {
            UnityEngine.Debug.LogWarning($"{WarningTag}{message}");
        }

        [HideInCallstack]
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD"), Conditional(SPARK_LOG), Conditional(SPARK_LOG_DEBUG)]
        public static void Warning(string message, UnityEngine.Object context)
        {
            UnityEngine.Debug.LogWarning($"{WarningTag}{message}", context);
        }

        [HideInCallstack]
        public static void Error(string message)
        {
            UnityEngine.Debug.LogError($"{ErrorTag}{message}");
        }

        [HideInCallstack]
        public static void Error(string message, UnityEngine.Object context)
        {
            UnityEngine.Debug.LogError($"{ErrorTag}{message}", context);
        }

        [HideInCallstack]
        public static void Exception(Exception exception)
        {
            UnityEngine.Debug.LogException(exception);
        }

        [HideInCallstack]
        public static void Exception(Exception exception, UnityEngine.Object context)
        {
            UnityEngine.Debug.LogException(exception, context);
        }
    }
}
