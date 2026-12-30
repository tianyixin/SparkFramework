using System;

namespace Spark.Runtime.Pool
{
    /// <summary>
    /// C# 对象池模块，未指定键时以类型全名为键
    /// </summary>
    public interface IObjectPools
    {
        /// <summary>
        /// 创建对象池，T 必须是对象的实际类型
        /// </summary>
        void Create<T>(Func<T> factory, PoolConfig config = null, Action<T> onReturn = null) where T : class;

        /// <summary>
        /// 按键创建对象池
        /// </summary>
        void Create<T>(string key, Func<T> factory, PoolConfig config = null, Action<T> onReturn = null) where T : class;

        /// <summary>
        /// 租借对象，池不存在时自动创建
        /// </summary>
        T Rent<T>(bool createPool = true) where T : class;

        /// <summary>
        /// 按键租借对象
        /// </summary>
        T Rent<T>(string key) where T : class;

        /// <summary>
        /// 归还对象，按对象的实际类型作键
        /// </summary>
        void Return<T>(T instance) where T : class;

        /// <summary>
        /// 按键归还对象
        /// </summary>
        void Return<T>(string key, T instance) where T : class;

        /// <summary>
        /// 清空空闲对象
        /// </summary>
        void Clear<T>() where T : class;

        /// <summary>
        /// 按键清空空闲对象
        /// </summary>
        void Clear(string key);

        /// <summary>
        /// 释放并移除对象池
        /// </summary>
        void Dispose<T>() where T : class;

        /// <summary>
        /// 按键释放并移除对象池
        /// </summary>
        void Dispose(string key);

        /// <summary>
        /// 清空所有池的空闲对象
        /// </summary>
        void ClearAll();
    }
}
