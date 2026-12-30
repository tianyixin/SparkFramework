namespace Spark.Runtime.Asset
{
    /// <summary>
    /// 资源包更新信息
    /// </summary>
    public readonly struct PackageUpdateInfo
    {
        /// <summary>
        /// 目标版本
        /// </summary>
        public string TargetVersion { get; }

        /// <summary>
        /// 待下载文件数
        /// </summary>
        public int FileCount { get; }

        /// <summary>
        /// 待下载总字节数
        /// </summary>
        public long TotalBytes { get; }

        public PackageUpdateInfo(string targetVersion, int fileCount, long totalBytes)
        {
            TargetVersion = targetVersion;
            FileCount = fileCount;
            TotalBytes = totalBytes;
        }
    }
}
