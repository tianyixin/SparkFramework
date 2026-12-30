using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Spark.Runtime.Asset;
using Spark.Runtime.Core;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using UnityEngine;
using UnityEngine.UI;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// UI 模块，维护界面打开顺序，加载与释放界面实例，并处理窗口焦点和动画
    /// </summary>
    internal sealed partial class UIModule : Module, IUIModule
    {
        private readonly UIRoot uiRoot;
        private IAssetModule assetModule;

        private Canvas rootCanvas;
        private UIWindow focusedWindow;
        private readonly List<UIViewEntry> activeEntries = new List<UIViewEntry>();
        private readonly List<UIViewEntry> closingEntries = new List<UIViewEntry>();

        public UIModule(UIRoot uiRoot)
        {
            this.uiRoot = uiRoot;
        }

        protected override void OnInit()
        {
            assetModule = Framework.Get<IAssetModule>();

            var settings = Framework.Settings.UI;
            var scaler = RootCanvas.GetComponent<CanvasScaler>();
            scaler.referenceResolution = settings.ReferenceResolution;
            scaler.matchWidthOrHeight = settings.MatchWidthOrHeight;
        }

        protected override void OnDispose()
        {
            OnViewOpened = null;
            OnViewClosed = null;
            OnFocusChanged = null;
            CloseAllAsync(false).SafeForget();
        }

        #region API

        public Canvas RootCanvas => rootCanvas ??= uiRoot.GetComponentInChildren<Canvas>();

        public void BindCamera(Camera camera)
        {
            var canvas = RootCanvas;
            if (camera == null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
                canvas.sortingLayerName = "Default";
                Log.Info("[Spark.UI]UI 恢复为 Overlay 渲染");
                return;
            }

            var settings = Framework.Settings.UI;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = settings.PlaneDistance;
            canvas.sortingLayerName = settings.SortingLayer;
            Log.Info($"[Spark.UI]UI 绑定渲染相机：{camera.name}");
        }

        public async UniTask<T> OpenAsync<T>(object data = null, bool playAnimation = true) where T : UIView
        {
            var entry = FindActiveEntry(typeof(T));
            if (entry != null)
            {
                if (entry.View == null)
                {
                    entry.OpenData = data;
                    return (T)await entry.OpenTcs.Task;
                }

                MoveEntryToTop(entry);
                entry.View.Refresh(data);
                if (entry.View.State == EUIViewState.Opened)
                    return (T)entry.View;

                return (T)await entry.OpenTcs.Task;
            }

            Log.Info($"[Spark.UI]打开界面：{typeof(T).NiceName()}");
            entry = new UIViewEntry(typeof(T), data, playAnimation);
            activeEntries.Add(entry);
            var openTask = entry.OpenTcs.Task;
            OpenEntryAsync(entry).SafeForget();
            return (T)await openTask;
        }

        public async UniTask<T> ReplaceAsync<T>(object data = null, bool playAnimation = true) where T : UIWindow
        {
            Log.Info($"[Spark.UI]替换界面：{typeof(T).NiceName()}");
            var top = GetTop();
            if (top != null)
            {
                await CloseAsync(top.GetType(), playAnimation);
                await UniTask.Yield();
            }

            return await OpenAsync<T>(data, playAnimation);
        }

        public UniTask CloseAsync<T>(bool playAnimation = true) where T : UIView
        {
            return CloseAsync(typeof(T), playAnimation);
        }

        public async UniTask CloseAsync(Type viewType, bool playAnimation = true)
        {
            var entry = FindActiveEntry(viewType);
            if (entry != null)
            {
                await CloseEntryAsync(entry, playAnimation);
                return;
            }

            for (var i = closingEntries.Count - 1; i >= 0; i--)
            {
                if (closingEntries[i].ViewType != viewType)
                    continue;

                await closingEntries[i].CloseTcs.Task;
                return;
            }
        }

        public async UniTask CloseAllAsync(bool playAnimation = true)
        {
            Log.Info("[Spark.UI]关闭全部界面");
            var entries = activeEntries.ToArray();
            for (var i = entries.Length - 1; i >= 0; i--)
            {
                await CloseEntryAsync(entries[i], playAnimation);
            }
        }

        public bool IsOpen<T>() where T : UIView
        {
            return FindActiveEntry(typeof(T)) != null;
        }

        public bool IsTop(UIView view)
        {
            return GetTop() == view;
        }

        public UIView GetTop()
        {
            for (var i = activeEntries.Count - 1; i >= 0; i--)
            {
                if (activeEntries[i].View is UIWindow window)
                    return window;
            }

            return null;
        }

        public T GetView<T>() where T : UIView
        {
            return (T)FindActiveEntry(typeof(T))?.View;
        }

        #endregion

        internal UniTask CloseEntryAsync(UIViewEntry entry, bool playAnimation)
        {
            if (entry.CloseTcs != null)
                return entry.CloseTcs.Task;
            if (entry.View == null)
            {
                if (activeEntries.Contains(entry))
                {
                    Log.Info($"[Spark.UI]关闭界面：{entry.ViewType.NiceName()}");
                    activeEntries.Remove(entry);
                    CancelOpenEntry(entry);
                }

                return UniTask.CompletedTask;
            }

            Log.Info($"[Spark.UI]关闭界面：{entry.ViewType.NiceName()}");
            entry.CloseTcs = new UniTaskCompletionSource();
            var closeTask = entry.CloseTcs.Task;
            Close(entry, playAnimation).SafeForget();
            return closeTask;

            async UniTask Close(UIViewEntry entry, bool playAnimation)
            {
                var closeTcs = entry.CloseTcs;
                try
                {
                    activeEntries.Remove(entry);
                    closingEntries.Add(entry);
                    if (entry.View.State == EUIViewState.Opening)
                        CancelOpenEntry(entry);

                    entry.View.BeginClose();
                    if (entry.View is UIWindow window)
                        RefreshFocus(closingWindow: window);
                    await PlayCloseAnimationAsync(entry.View, playAnimation);

                    entry.View.CompleteClose();
                    if (entry.View is UIPopup { EnableMask: true })
                        RefreshPopupMasks();

                    closingEntries.Remove(entry);
                    OnViewClosed?.Invoke(new UIViewClosedArgs(entry.View));
                    assetModule.ReleaseInstance(entry.View.gameObject);
                    closeTcs.TrySetResult();
                }
                catch (OperationCanceledException exception)
                {
                    closeTcs.TrySetCanceled(exception.CancellationToken);
                }
                catch (Exception exception)
                {
                    closeTcs.TrySetException(exception);
                }
            }

            void CancelOpenEntry(UIViewEntry entry)
            {
                var cancellationSource = entry.CancellationSource;
                var cancellationToken = cancellationSource.Token;
                try
                {
                    cancellationSource.Cancel();
                }
                finally
                {
                    cancellationSource.Dispose();
                    entry.OpenTcs.TrySetCanceled(cancellationToken);
                }
            }
        }

        private async UniTask OpenEntryAsync(UIViewEntry entry)
        {
            var cancellationToken = entry.CancellationSource.Token;
            try
            {
                var instance = await assetModule.InstantiateAsync(entry.ViewType.Name, cancellationToken: cancellationToken);
                if (cancellationToken.IsCancellationRequested)
                {
                    assetModule.ReleaseInstance(instance);
                    return;
                }

                entry.View = (UIView)instance.GetComponent(entry.ViewType);
                PlaceActiveEntry(entry);
                entry.View.BeginOpen(entry.OpenData);
                if (entry.View is UIWindow)
                    RefreshFocus();
                if (entry.View is UIPopup { EnableMask: true } popup)
                    RefreshPopupMasks();

                await PlayOpenAnimationAsync(entry.View, entry.OpenPlayAnimation, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();

                entry.View.CompleteOpen();
                if (entry.View is UIWindow window)
                    RefreshFocus(openedWindow: window);

                entry.OpenData = null;
                entry.CancellationSource.Dispose();
                OnViewOpened?.Invoke(new UIViewOpenedArgs(entry.View));
                entry.OpenTcs.TrySetResult(entry.View);
            }
            catch (OperationCanceledException)
            {
                entry.OpenTcs.TrySetCanceled(cancellationToken);
            }
            catch (Exception exception)
            {
                entry.OpenTcs.TrySetException(exception);
            }
        }

        private async UniTask PlayOpenAnimationAsync(UIView view, bool playAnimation, CancellationToken cancellationToken)
        {
            if (view is not UIWindow window)
                return;

            var animation = window.Animation?.OpenAnimation;
            if (animation == null)
                return;
            if (playAnimation)
                await animation.PlayAsync(cancellationToken);
            else
                animation.Complete();
        }

        private async UniTask PlayCloseAnimationAsync(UIView view, bool playAnimation)
        {
            if (view is not UIWindow window)
                return;

            var animation = window.Animation?.CloseAnimation;
            if (animation == null)
                return;
            if (playAnimation)
                await animation.PlayAsync(CancellationToken.None);
            else
                animation.Complete();
        }

        private UIViewEntry FindActiveEntry(Type viewType)
        {
            for (var i = activeEntries.Count - 1; i >= 0; i--)
            {
                if (activeEntries[i].ViewType == viewType)
                    return activeEntries[i];
            }

            return null;
        }

        private void PlaceActiveEntry(UIViewEntry entry)
        {
            activeEntries.Remove(entry);
            uiRoot.InsertView(entry.View);
            InsertActiveEntry(entry);
            uiRoot.OrderViews(activeEntries);
        }

        private void MoveEntryToTop(UIViewEntry entry)
        {
            activeEntries.Remove(entry);
            InsertActiveEntry(entry);
            uiRoot.OrderViews(activeEntries);
            if (entry.View is UIWindow)
                RefreshFocus();
            if (entry.View is UIPopup { EnableMask: true })
                RefreshPopupMasks();
        }

        private void InsertActiveEntry(UIViewEntry entry)
        {
            var index = 0;
            while (index < activeEntries.Count)
            {
                var current = activeEntries[index];
                if (current.View == null || Compare(entry.View, current.View) < 0)
                    break;
                index++;
            }

            activeEntries.Insert(index, entry);
            return;

            int Compare(UIView left, UIView right)
            {
                var layerComparison = left.Layer.CompareTo(right.Layer);
                return layerComparison != 0 ? layerComparison : left.Order.CompareTo(right.Order);
            }
        }

        private void RefreshFocus(UIWindow openedWindow = null, UIWindow closingWindow = null)
        {
            var nextFocus = default(UIWindow);
            for (var i = activeEntries.Count - 1; i >= 0; i--)
            {
                if (activeEntries[i].View is not UIWindow window)
                    continue;

                if (window.State == EUIViewState.Opened)
                    nextFocus = window;
                break;
            }

            if (focusedWindow == nextFocus)
                return;

            var previousFocus = focusedWindow;
            focusedWindow = nextFocus;
            if (previousFocus != null && previousFocus != closingWindow)
                previousFocus.Pause();
            if (nextFocus != null && nextFocus != openedWindow)
                nextFocus.Resume();
            OnFocusChanged?.Invoke(new UIFocusChangedArgs(previousFocus, nextFocus));
        }

        private void RefreshPopupMasks()
        {
            var selected = false;
            for (var i = activeEntries.Count - 1; i >= 0; i--)
            {
                if (activeEntries[i].View is not UIPopup { EnableMask: true } popup)
                    continue;

                var visible = selected == false && popup.Mask.alpha > 0f;
                popup.Mask.SetVisible(visible);
                if (visible)
                    selected = true;
            }
        }
    }
}