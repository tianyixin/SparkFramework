using System;
using Spark.Runtime.Core;
using UnityEngine;

namespace Spark.Runtime.Audio
{
    /// <summary>
    /// 一次声音播放的句柄，停止或播放结束后失效
    /// </summary>
    public interface IAudioHandle : IDisposableObject
    {
        /// <summary>
        /// 声音键
        /// </summary>
        string Key { get; }

        /// <summary>
        /// 所属分组
        /// </summary>
        EAudioGroup GroupType { get; }

        /// <summary>
        /// 音量，范围 0 到 1
        /// </summary>
        float Volume { get; set; }

        /// <summary>
        /// 音调，范围 0 到 2
        /// </summary>
        float Pitch { get; set; }

        /// <summary>
        /// 播放位置，仅对三维声音有效
        /// </summary>
        Vector3 Position { get; set; }

        /// <summary>
        /// 声音停止时触发，已结束时订阅会立即触发
        /// </summary>
        event Action OnCompleted;

        /// <summary>
        /// 暂停
        /// </summary>
        void Pause();

        /// <summary>
        /// 恢复
        /// </summary>
        void Resume();

        /// <summary>
        /// 停止，可淡出
        /// </summary>
        void Stop(bool fade = false);
    }
}