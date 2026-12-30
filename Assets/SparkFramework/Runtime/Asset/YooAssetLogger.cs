using System;
using UnityEngine;

namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 将 YooAsset 日志转接到框架日志
    /// </summary>
    internal sealed class YooAssetLogger : YooAsset.ILogger
    {
        [HideInCallstack]
        public void Log(string message)
        {
            Logger.Log.Debug($"[YooAsset]{message}");
        }

        [HideInCallstack]
        public void LogWarning(string message)
        {
            Logger.Log.Warning($"[YooAsset]{message}");
        }

        [HideInCallstack]
        public void LogError(string message)
        {
            Logger.Log.Error($"[YooAsset]{message}");
        }

        [HideInCallstack]
        public void LogException(Exception exception)
        {
            Logger.Log.Exception(exception);
        }
    }
}
