using System;
using System.Collections.Generic;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using UnityEngine;

namespace Spark.Runtime.Core
{
    public sealed partial class Framework
    {
        private readonly Dictionary<Type, Module> moduleDict = new Dictionary<Type, Module>();
        private readonly List<(Module Module, Type Contract)> moduleOrder = new List<(Module Module, Type Contract)>();

        /// <summary>
        /// 创建并注册模块
        /// </summary>
        public static TModule Register<TModule>() where TModule : Module, new()
        {
            return instance.RegisterModule(new TModule(), null);
        }

        /// <summary>
        /// 注册模块实例
        /// </summary>
        public static TModule Register<TModule>(TModule module) where TModule : Module
        {
            return instance.RegisterModule(module, null);
        }

        /// <summary>
        /// 创建并注册模块，同时可按接口获取
        /// </summary>
        public static TContract Register<TContract, TModule>() where TContract : class where TModule : Module, TContract, new()
        {
            return instance.RegisterModule(new TModule(), typeof(TContract));
        }

        /// <summary>
        /// 注册模块实例，同时可按接口获取
        /// </summary>
        public static TContract Register<TContract, TModule>(TModule module) where TContract : class where TModule : Module, TContract
        {
            return instance.RegisterModule(module, typeof(TContract));
        }

        /// <summary>
        /// 按模块类型或接口获取模块
        /// </summary>
        public static T Get<T>() where T : class
        {
            if (TryGet<T>(out var module))
                return module;

            throw new KeyNotFoundException($"[Spark.Framework]模块未注册：{typeof(T).NiceFullName()}");
        }

        /// <summary>
        /// 尝试按模块类型或接口获取模块
        /// </summary>
        public static bool TryGet<T>(out T module) where T : class
        {
            var found = instance.moduleDict.TryGetValue(typeof(T), out var registered);
            module = registered as T;
            return found;
        }

        /// <summary>
        /// 移除并释放模块
        /// </summary>
        public static void Remove<T>() where T : class
        {
            var framework = instance;
            if (framework.moduleDict.TryGetValue(typeof(T), out var module) == false)
                throw new KeyNotFoundException($"[Spark.Framework]模块未注册：{typeof(T).NiceFullName()}");

            var index = framework.moduleOrder.FindIndex(entry => entry.Module == module);
            var contract = framework.moduleOrder[index].Contract;
            framework.moduleDict.Remove(module.GetType());
            if (contract != null)
                framework.moduleDict.Remove(contract);

            framework.moduleOrder.RemoveAt(index);
            module.Dispose();
            Log.Info($"[Spark.Framework]移除模块：{module.GetType().NiceName()}");
        }

        private TModule RegisterModule<TModule>(TModule module, Type contract) where TModule : Module
        {
            var moduleType = module.GetType();
            if (contract != null && contract.IsInterface == false)
                throw new InvalidOperationException($"[Spark.Framework]模块契约必须是接口：{contract.NiceFullName()}");
            if (contract != null && moduleDict.ContainsKey(contract))
                throw new InvalidOperationException($"[Spark.Framework]模块契约已注册：{contract.NiceFullName()}");
            if (moduleDict.ContainsKey(moduleType))
                throw new InvalidOperationException($"[Spark.Framework]模块已注册：{moduleType.NiceFullName()}");

            module.Init();
            moduleDict.Add(moduleType, module);
            if (contract != null)
                moduleDict.Add(contract, module);

            moduleOrder.Add((module, contract));
            Log.Info($"[Spark.Framework]注册模块：{moduleType.NiceName()}");
            return module;
        }

        private void ReleaseModules()
        {
            for (var i = moduleOrder.Count - 1; i >= 0; i--)
            {
                try
                {
                    moduleOrder[i].Module.Dispose();
                }
                catch (Exception exception)
                {
                    Log.Exception(exception);
                }
            }

            moduleDict.Clear();
            moduleOrder.Clear();
        }
    }
}