using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using UnityEngine;

namespace Spark.Runtime.Core
{
    /// <summary>
    /// 循环模块，将登记对象接入 PlayerLoop，按帧分发各类更新回调
    /// </summary>
    internal sealed class LoopModule : Module, ILoopModule
    {
        private HashSet<ILoopable> loopables = new HashSet<ILoopable>(100);
        private List<ILoopable> loopablesToAdd = new List<ILoopable>(50);
        private List<ILoopable> loopablesToRemove = new List<ILoopable>(50);

        private List<IUnscaledUpdate> unscaledUpdateList = new List<IUnscaledUpdate>(100);
        private List<IUpdate> updateList = new List<IUpdate>(100);
        private List<ILateUpdate> lateUpdateList = new List<ILateUpdate>(100);
        private List<IFixedUpdate> fixedUpdateList = new List<IFixedUpdate>(100);

        protected override void OnInit()
        {
            PlayerLoopHelper.AddAction(PlayerLoopTiming.LastEarlyUpdate, new LoopItem(this, HandleLoopables));
            PlayerLoopHelper.AddAction(PlayerLoopTiming.FixedUpdate, new LoopItem(this, FixedUpdate));
            PlayerLoopHelper.AddAction(PlayerLoopTiming.Update, new LoopItem(this, Update));
            PlayerLoopHelper.AddAction(PlayerLoopTiming.PreLateUpdate, new LoopItem(this, LateUpdate));
        }

        protected override void OnDispose()
        {
            loopables.Clear();
            loopablesToAdd.Clear();
            loopablesToRemove.Clear();
            unscaledUpdateList.Clear();
            updateList.Clear();
            lateUpdateList.Clear();
            fixedUpdateList.Clear();
        }

        public void Register<T>(T t) where T : class, ILoopable
        {
            if (IsDisposed)
            {
                Log.Error("[Spark.Loop]循环模块已释放");
                return;
            }

            if (loopablesToAdd.Contains(t))
            {
                Log.Error($"[Spark.Loop]循环对象已在待注册列表：{t.GetType().NiceFullName()}");
                return;
            }

            loopablesToAdd.Add(t);
        }

        public void Unregister<T>(T t) where T : class, ILoopable
        {
            if (IsDisposed)
            {
                Log.Error("[Spark.Loop]循环模块已释放");
                return;
            }

            loopablesToAdd.Remove(t);
            loopablesToRemove.Add(t);
        }

        private void HandleLoopables()
        {
            if (loopablesToRemove.Count > 0)
            {
                foreach (var loopable in loopablesToRemove)
                {
                    if (loopables.Remove(loopable) == false)
                        continue;

                    if (loopable is IUnscaledUpdate unscaledUpdate) unscaledUpdateList.Remove(unscaledUpdate);
                    if (loopable is IUpdate update) updateList.Remove(update);
                    if (loopable is ILateUpdate lateUpdate) lateUpdateList.Remove(lateUpdate);
                    if (loopable is IFixedUpdate fixedUpdate) fixedUpdateList.Remove(fixedUpdate);
                }

                loopablesToRemove.Clear();
            }

            if (loopablesToAdd.Count > 0)
            {
                foreach (var loopable in loopablesToAdd)
                {
                    if (loopables.Add(loopable) == false)
                    {
                        Log.Error($"[Spark.Loop]循环对象已注册：{loopable.GetType().NiceFullName()}");
                        continue;
                    }

                    if (loopable is IStart startable) startable.OnStart();
                    if (loopable is IUnscaledUpdate unscaledUpdateable) unscaledUpdateList.Add(unscaledUpdateable);
                    if (loopable is IUpdate updateable) updateList.Add(updateable);
                    if (loopable is ILateUpdate lateUpdateable) lateUpdateList.Add(lateUpdateable);
                    if (loopable is IFixedUpdate fixedUpdateable) fixedUpdateList.Add(fixedUpdateable);
                }

                loopablesToAdd.Clear();
            }
        }

        #region Loop

        private void Update()
        {
            foreach (var loopable in unscaledUpdateList)
            {
                if (loopablesToRemove.Count > 0 && loopablesToRemove.Contains(loopable))
                    continue;

                try
                {
                    loopable.OnUnscaledUpdate(Time.unscaledDeltaTime);
                }
                catch (Exception exception)
                {
                    Log.Exception(exception);
                }
            }

            foreach (var loopable in updateList)
            {
                if (loopablesToRemove.Count > 0 && loopablesToRemove.Contains(loopable))
                    continue;

                try
                {
                    loopable.OnUpdate(Time.deltaTime);
                }
                catch (Exception exception)
                {
                    Log.Exception(exception);
                }
            }
        }

        private void FixedUpdate()
        {
            foreach (var loopable in fixedUpdateList)
            {
                if (loopablesToRemove.Count > 0 && loopablesToRemove.Contains(loopable))
                    continue;

                try
                {
                    loopable.OnFixedUpdate(Time.fixedDeltaTime);
                }
                catch (Exception exception)
                {
                    Log.Exception(exception);
                }
            }
        }

        private void LateUpdate()
        {
            foreach (var loopable in lateUpdateList)
            {
                if (loopablesToRemove.Count > 0 && loopablesToRemove.Contains(loopable))
                    continue;

                try
                {
                    loopable.OnLateUpdate(Time.deltaTime);
                }
                catch (Exception exception)
                {
                    Log.Exception(exception);
                }
            }
        }

        #endregion

        /// <summary>
        /// 将模块回调接入 PlayerLoop，模块释放后退出
        /// </summary>
        private sealed class LoopItem : IPlayerLoopItem
        {
            private readonly LoopModule module;
            private readonly Action callback;

            public LoopItem(LoopModule module, Action callback)
            {
                this.module = module;
                this.callback = callback;
            }

            public bool MoveNext()
            {
                if (module.IsDisposed)
                    return false;

                try
                {
                    callback.Invoke();
                }
                catch (Exception exception)
                {
                    Log.Exception(exception);
                }

                return true;
            }
        }
    }
}
