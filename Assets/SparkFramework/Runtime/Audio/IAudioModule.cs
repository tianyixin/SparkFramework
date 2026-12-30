using UnityEngine;

namespace Spark.Runtime.Audio
{
    /// <summary>
    /// 声音模块，按声音目录中的键播放声音
    /// </summary>
    public interface IAudioModule
    {
        /// <summary>
        /// 播放二维声音，播放失败时返回无效句柄
        /// </summary>
        IAudioHandle Play(string key, bool fade = false, float? volume = null, float? pitch = null);

        /// <summary>
        /// 在指定位置播放三维声音，播放失败时返回无效句柄
        /// </summary>
        IAudioHandle Play(string key, Vector3 position, bool fade = false, float? volume = null, float? pitch = null);

        /// <summary>
        /// 音乐分组，同时只播放一首，切换时停止上一首
        /// </summary>
        IAudioGroup Music { get; }

        /// <summary>
        /// 环境音分组
        /// </summary>
        IAudioGroup Ambient { get; }

        /// <summary>
        /// 语音分组
        /// </summary>
        IAudioGroup Voice { get; }

        /// <summary>
        /// 音效分组
        /// </summary>
        IAudioGroup Sfx { get; }

        /// <summary>
        /// 界面音分组
        /// </summary>
        IAudioGroup UI { get; }

        /// <summary>
        /// 总音量，范围 0 到 1
        /// </summary>
        float Volume { get; set; }

        /// <summary>
        /// 是否全部静音
        /// </summary>
        bool Mute { get; set; }

        /// <summary>
        /// 是否全部暂停
        /// </summary>
        bool IsPaused { get; }

        /// <summary>
        /// 切换生效的声音监听器
        /// </summary>
        void SetListener(AudioListener listener);

        /// <summary>
        /// 暂停全部声音
        /// </summary>
        void Pause();

        /// <summary>
        /// 恢复全部声音
        /// </summary>
        void Resume();

        /// <summary>
        /// 停止全部声音
        /// </summary>
        void Stop(bool fade = false);

        /// <summary>
        /// 释放未在播放的声音片段
        /// </summary>
        void ClearClipCache();
    }
}
