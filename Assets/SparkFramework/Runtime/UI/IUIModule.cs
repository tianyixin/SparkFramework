using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// UI 模块，同一类型的界面同时只存在一个
    /// </summary>
    public interface IUIModule
    {
        /// <summary>
        /// UI 模块根节点
        /// </summary>
        Canvas RootCanvas { get; }

        /// <summary>
        /// 界面打开完成时触发
        /// </summary>
        event Action<UIViewOpenedArgs> OnViewOpened;

        /// <summary>
        /// 界面关闭完成时触发，回调结束后实例会被回收
        /// </summary>
        event Action<UIViewClosedArgs> OnViewClosed;

        /// <summary>
        /// 焦点窗口变化时触发
        /// </summary>
        event Action<UIFocusChangedArgs> OnFocusChanged;

        /// <summary>
        /// 设置 UI 渲染相机
        /// </summary>
        void BindCamera(Camera camera);

        /// <summary>
        /// 打开界面，已打开或正在打开时置顶并刷新数据，返回该界面
        /// </summary>
        UniTask<T> OpenAsync<T>(object data = null, bool playAnimation = true) where T : UIView;

        /// <summary>
        /// 关闭顶层窗口后打开窗口
        /// </summary>
        UniTask<T> ReplaceAsync<T>(object data = null, bool playAnimation = true) where T : UIWindow;

        /// <summary>
        /// 关闭界面
        /// </summary>
        UniTask CloseAsync<T>(bool playAnimation = true) where T : UIView;

        /// <summary>
        /// 关闭界面
        /// </summary>
        UniTask CloseAsync(Type viewType, bool playAnimation = true);

        /// <summary>
        /// 从顶层开始依次关闭全部界面
        /// </summary>
        UniTask CloseAllAsync(bool playAnimation = true);

        /// <summary>
        /// 界面是否已打开或正在打开
        /// </summary>
        bool IsOpen<T>() where T : UIView;

        /// <summary>
        /// 是否为顶层窗口
        /// </summary>
        bool IsTop(UIView view);

        /// <summary>
        /// 获取顶层窗口，没有时为 null
        /// </summary>
        UIView GetTop();

        /// <summary>
        /// 获取已打开或正在打开的界面，没有时为 null
        /// </summary>
        T GetView<T>() where T : UIView;
    }
}