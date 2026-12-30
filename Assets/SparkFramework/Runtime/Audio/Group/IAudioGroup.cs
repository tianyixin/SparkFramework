namespace Spark.Runtime.Audio
{
    /// <summary>
    /// 声音分组，统一控制组内声音
    /// </summary>
    public interface IAudioGroup
    {
        /// <summary>
        /// 分组类型
        /// </summary>
        EAudioGroup GroupType { get; }

        /// <summary>
        /// 分组音量，范围 0 到 1
        /// </summary>
        float Volume { get; set; }

        /// <summary>
        /// 是否静音
        /// </summary>
        bool Mute { get; set; }

        /// <summary>
        /// 是否暂停
        /// </summary>
        bool IsPaused { get; }

        /// <summary>
        /// 暂停组内全部声音
        /// </summary>
        void Pause();

        /// <summary>
        /// 恢复组内全部声音
        /// </summary>
        void Resume();

        /// <summary>
        /// 停止组内全部声音
        /// </summary>
        void Stop(bool fade = false);
    }
}
