namespace Spark.Runtime.Core
{
    /// <summary>
    /// 可登记到循环模块的对象
    /// </summary>
    public interface ILoopable
    {
    }

    /// <summary>
    /// 加入循环时回调一次
    /// </summary>
    public interface IStart : ILoopable
    {
        protected internal void OnStart();
    }

    /// <summary>
    /// 每帧按缩放时间回调
    /// </summary>
    public interface IUpdate : ILoopable
    {
        protected internal void OnUpdate(float deltaTime);
    }

    /// <summary>
    /// 每帧按真实时间回调
    /// </summary>
    public interface IUnscaledUpdate : ILoopable
    {
        protected internal void OnUnscaledUpdate(float deltaTime);
    }

    /// <summary>
    /// 每个物理帧回调
    /// </summary>
    public interface IFixedUpdate : ILoopable
    {
        protected internal void OnFixedUpdate(float deltaTime);
    }

    /// <summary>
    /// 每帧在 Update 之后回调
    /// </summary>
    public interface ILateUpdate : ILoopable
    {
        protected internal void OnLateUpdate(float deltaTime);
    }
}
