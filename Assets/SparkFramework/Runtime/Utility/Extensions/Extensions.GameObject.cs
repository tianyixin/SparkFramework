using System;
using Spark.Runtime.Core;
using Spark.Runtime.Logger;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Spark.Runtime.Extensions
{
    public static partial class Extensions
    {
        #region RectTransform

        public static RectTransform AsRectTransform(this Transform transform) => (RectTransform)transform;

        public static RectTransform GetRectTransform(this GameObject gameObject) => gameObject.transform.AsRectTransform();

        #endregion

        #region Coroutine

        public static Action ToCancellationAction(this Coroutine coroutine, MonoBehaviour behaviour)
        {
            return () => behaviour.StopCoroutine(coroutine);
        }

        public static ICancellationHandle ToCancellationHandle(this Coroutine coroutine, MonoBehaviour behaviour)
        {
            throw new NotImplementedException("[Spark.Utility]协程转取消句柄尚未实现");
        }

        #endregion

        #region Destroy

        public static void DontDestroyOnLoad(this GameObject gameObject)
        {
            Object.DontDestroyOnLoad(gameObject);
        }

        public static void Destroy(this Object obj, float delay = 0)
        {
            Object.Destroy(obj, delay);
        }

        public static void Destroy(this GameObject gameObject, float delay = 0)
        {
            Object.Destroy(gameObject, delay);
        }

        public static void DestroyImmediate(this Object obj, bool allowDestroyingAssets = false)
        {
            Object.DestroyImmediate(obj, allowDestroyingAssets);
        }

        public static void DestroyImmediate(this GameObject gameObject, bool allowDestroyingAssets = false)
        {
            Object.DestroyImmediate(gameObject, allowDestroyingAssets);
        }

        #endregion

        #region Component

        public static T GetOrAddComponent<T>(this GameObject gameObject) where T : Component
        {
            var component = gameObject.GetComponent<T>();
            return component.CheckNull() ?? gameObject.AddComponent<T>();
        }

        public static Component GetOrAddComponent(this GameObject gameObject, Type type)
        {
            var component = gameObject.GetComponent(type);
            return component.CheckNull() ?? gameObject.AddComponent(type);
        }

        public static T GetOrAddComponent<T>(this Component component) where T : Component
        {
            return component.gameObject.GetOrAddComponent<T>();
        }

        public static Component GetOrAddComponent(this Component component, Type type)
        {
            return component.gameObject.GetOrAddComponent(type);
        }

        /// <summary>
        /// 获取直接子节点的指定组件，默认只包含激活的子节点
        /// </summary>
        public static T GetComponentInSon<T>(this GameObject gameObject, bool includeInactive = false) where T : Component
        {
            var transform = gameObject.transform;
            var count = transform.childCount;
            for (var i = 0; i < count; i++)
            {
                var child = transform.GetChild(i);
                if (includeInactive == false && child.gameObject.activeSelf == false)
                    continue;

                var component = child.GetComponent<T>();
                if (component != null)
                    return component;
            }

            return null;
        }

        /// <summary>
        /// 获取直接子节点的指定组件，默认只包含激活的子节点
        /// </summary>
        public static T[] GetComponentsInSons<T>(this GameObject gameObject, bool includeInactive = false) where T : Component
        {
            var transform = gameObject.transform;
            if (transform.childCount == 0)
                return Array.Empty<T>();

            var list = ListPool<T>.Get();
            try
            {
                for (var i = 0; i < transform.childCount; i++)
                {
                    var child = transform.GetChild(i);
                    if (includeInactive == false && child.gameObject.activeSelf == false)
                        continue;

                    var component = child.GetComponent<T>();
                    if (component != null)
                        list.Add(component);
                }

                return list.ToArray();
            }
            finally
            {
                ListPool<T>.Release(list);
            }
        }

        /// <summary>
        /// 获取直接子节点，默认只包含激活的子节点
        /// </summary>
        public static Transform[] GetSons(this Transform transform, bool includeInactive = false)
        {
            if (transform.childCount == 0)
                return Array.Empty<Transform>();

            var list = ListPool<Transform>.Get();
            try
            {
                for (var i = 0; i < transform.childCount; i++)
                {
                    var child = transform.GetChild(i);
                    if (includeInactive == false && child.gameObject.activeSelf == false)
                        continue;
                        
                    list.Add(child);
                }

                return list.ToArray();
            }
            finally
            {
                ListPool<Transform>.Release(list);
            }
        }

        #endregion

        #region SetActive

        public static void SetActiveByAlpha(this GameObject gameObject, bool active, float activeAlpha = 1)
        {
            var canvasGroup = gameObject.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                Log.Error($"[Spark.Utility]缺少 CanvasGroup 组件：{gameObject.name}");
                return;
            }

            canvasGroup.alpha = active ? activeAlpha : 0;
        }

        public static void SetActiveByScale(this GameObject gameObject, bool active, Vector3? activeScale = default)
        {
            gameObject.transform.localScale = active ? activeScale ?? Vector3.one : Vector3.zero;
        }

        #endregion
    }
}