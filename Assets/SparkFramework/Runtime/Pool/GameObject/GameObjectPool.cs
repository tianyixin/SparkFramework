using System;
using System.Collections.Generic;
using Spark.Runtime.Asset;
using Spark.Runtime.Core;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Spark.Runtime.Pool
{
    /// <summary>
    /// GameObject 池，缓存归还的实例并追踪已租借的实例
    /// </summary>
    internal sealed class GameObjectPool : PoolBase
    {
        private readonly GameObjectTemplate template;
        private readonly Action<GameObject> onReturn;
        private readonly Transform cacheRoot;
        private readonly HashSet<GameObject> rentedInstances = new HashSet<GameObject>();
        private Action<GameObjectPool> onDisposed;

        internal GameObjectPool(GameObjectTemplate template, PoolConfig config, Transform root, Action<GameObject> onReturn, Action<GameObjectPool> onDisposed) : base(config)
        {
            this.template = template;
            this.onReturn = onReturn;
            this.onDisposed = onDisposed;
            cachedItems = new List<CachedItem>(Config.PrewarmCount);
            cacheRoot = new GameObject($"[Pool_{template.prefab.name}]").transform;
            cacheRoot.SetParent(root, false);
            cacheRoot.gameObject.SetActive(false);
            for (var i = 0; i < Config.PrewarmCount; i++)
            {
                var instance = CreateInstance();
                cachedItems.Add(new CachedItem(instance, Time.realtimeSinceStartupAsDouble));
            }
        }

        public GameObject Rent(Transform parent = null)
        {
            if (IsDisposed)
            {
                Log.Error("[Spark.Pool]GameObject 池已释放");
                return null;
            }

            GameObject instance;
            if (cachedItems.Count > 0)
            {
                var index = cachedItems.Count - 1;
                instance = cachedItems[index].Instance as GameObject;
                cachedItems.RemoveAt(index);
            }
            else
                instance = CreateInstance();

            rentedInstances.Add(instance);
            lastOperationTime = Time.realtimeSinceStartupAsDouble;
            instance.transform.SetParent(parent, false);
            if (parent == null)
                SceneManager.MoveGameObjectToScene(instance, SceneManager.GetActiveScene());
            instance.SetActive(true);
            return instance;
        }

        public void Return(GameObject instance)
        {
            if (IsDisposed)
            {
                if (instance.GetComponent<IPoolable>() is { } poolable)
                    poolable.OnReturn();
                instance.Destroy();
                return;
            }

            if (Framework.Settings.Pool.ShouldCheckSafety)
            {
                var tracker = instance.GetComponent<InstanceTracker>();
                if (tracker == null || tracker.poolRef?.GetTarget() != this)
                {
                    Log.Error("[Spark.Pool]实例不属于本池，将执行销毁");
                    if (instance.GetComponent<IPoolable>() is { } poolable)
                        poolable.OnReturn();
                    instance.Destroy();
                    return;
                }

                foreach (var entry in cachedItems)
                {
                    if (ReferenceEquals(entry.Instance, instance))
                    {
                        Log.Error("[Spark.Pool]实例已在池缓存中，忽略重复归还");
                        return;
                    }
                }
            }

            rentedInstances.Remove(instance);
            InvokeReturnCallback(instance);
            lastOperationTime = Time.realtimeSinceStartupAsDouble;
            instance.SetActive(false);
            instance.transform.SetParent(cacheRoot, false);
            UpdateCapacity();
            if (cachedItems.Count < MaxCacheCount)
                cachedItems.Add(new CachedItem(instance, lastOperationTime));
            else
                instance.Destroy();
        }

        internal override void ReturnObject(object instance)
        {
            Return((GameObject)instance);
        }

        internal void OnInstanceDestroyed(GameObject instance)
        {
            rentedInstances.Remove(instance);
        }

        internal override void Sweep(double now)
        {
            rentedInstances.RemoveWhere(instance => instance == null);
            if (Config.AutoRelease && rentedInstances.Count == 0 && now - lastOperationTime >= Framework.Settings.Pool.IdlePoolClearSeconds)
            {
                Dispose();
                return;
            }

            base.Sweep(now);
        }

        protected override void OnRemoveItem(int count)
        {
            for (var i = 0; i < count; i++)
            {
                ((GameObject)cachedItems[i].Instance).Destroy();
            }
        }

        protected override void OnDispose()
        {
            onDisposed.Invoke(this);
            onDisposed = null;
            rentedInstances.Clear();
            RemoveCache(cachedItems.Count);
            cacheRoot.gameObject.Destroy();
            template.Dispose();
        }

        private GameObject CreateInstance()
        {
            var instance = Object.Instantiate(template.prefab, cacheRoot, false);
            instance.SetActive(false);
            instance.GetOrAddComponent<InstanceTracker>().Bind(this);
            return instance;
        }

        private void InvokeReturnCallback(GameObject instance)
        {
            try
            {
                if (onReturn != null)
                    onReturn.Invoke(instance);
                else if (instance.GetComponent<IPoolable>() is { } poolable)
                    poolable.OnReturn();
                else
                    Log.Error("[Spark.Pool]实例根节点缺少归还回调");
            }
            catch (Exception exception)
            {
                Log.Exception(exception);
            }
        }
    }
}