using System;
using Spark.Runtime.Core;
using Spark.Runtime.UI;

namespace Spark.Runtime.Extensions
{
    /// <summary>
    /// 框架核心类型的扩展方法
    /// </summary>
    public static partial class Extensions
    {
        /// <summary>
        /// 登记到释放集合
        /// </summary>
        public static void AddTo(this IDisposable disposable, IDisposableBag bag)
        {
            bag.Add(disposable);
        }

        /// <summary>
        /// 登记到持有者的释放集合
        /// </summary>
        public static void AddTo(this IDisposable disposable, IDisposableBagOwner owner)
        {
            owner.DisposableBag.Add(disposable);
        }

        /// <summary>
        /// 转为循环对象，用于调用循环扩展方法
        /// </summary>
        public static ILoopable AsLoopable(this ILoopable loopable)
        {
            return loopable;
        }

        /// <summary>
        /// 登记到循环模块
        /// </summary>
        public static void Register(this ILoopable loopable)
        {
            Framework.Get<ILoopModule>().Register(loopable);
        }

        /// <summary>
        /// 从循环模块注销
        /// </summary>
        public static void Unregister(this ILoopable loopable)
        {
            Framework.Get<ILoopModule>().Unregister(loopable);
        }

        /// <summary>
        /// 关闭窗口
        /// </summary>
        public static void Close(this UIView window, bool playAnimation = true)
        {
            Framework.Get<IUIModule>().CloseAsync(window.GetType(), playAnimation).SafeForget();
        }
    }
}