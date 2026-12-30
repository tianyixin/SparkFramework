namespace Spark.Runtime.Core
{
    /// <summary>
    /// 带消息的进度上报
    /// </summary>
    public interface IProgress<in TProgress, in TMessage>
    {
        void Report(TProgress progress, TMessage message = default);
    }
}
