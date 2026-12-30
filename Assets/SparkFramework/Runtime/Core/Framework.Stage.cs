using System;
using Cysharp.Threading.Tasks;
using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using UnityEngine;

namespace Spark.Runtime.Core
{
    public sealed partial class Framework
    {
        private Stage currentStage;
        private Type targetStageType;
        private UniTaskCompletionSource switchTcs;

        /// <summary>
        /// 当前 Stage，切换期间可能为 null
        /// </summary>
        public static Stage CurrentStage => instance.currentStage;

        /// <summary>
        /// 是否正在切换 Stage
        /// </summary>
        public static bool IsSwitching => instance.targetStageType != null;

        /// <summary>
        /// 切换到指定 Stage，切换中再次切到同一 Stage 时返回同一任务
        /// </summary>
        public static UniTask SwitchAsync<TStage>(Transition transition = null) where TStage : Stage, new()
        {
            return instance.SwitchAsync(typeof(TStage), () => new TStage(), transition);
        }

        private UniTask SwitchAsync(Type targetType, Func<Stage> createFunc, Transition transition = null)
        {
            if (targetStageType != null)
            {
                if (targetStageType == targetType)
                {
                    Log.Warning($"[Spark.Framework]Stage 正在切换：{targetType.NiceFullName()}");
                    return switchTcs.Task;
                }

                throw new InvalidOperationException($"[Spark.Framework]Stage 切换进行中：{targetStageType.NiceFullName()}");
            }

            var tcs = new UniTaskCompletionSource();
            var sourceType = currentStage?.GetType();
            targetStageType = targetType;
            switchTcs = tcs;
            Log.Info($"[Spark.Framework]Stage 切换开始：{sourceType?.NiceName() ?? "无"} -> {targetType.NiceName()}");
            transition ??= new Transition();
            transition.Bind(sourceType, targetType);
            RunAsync().SafeForget();
            return tcs.Task;

            async UniTask RunAsync()
            {
                try
                {
                    await transition.BeforeExitAsync();

                    if (currentStage != null)
                    {
                        transition.ProgressStart = 0f;
                        await currentStage.ExitAsync(transition.Parameter, transition);
                        currentStage = null;
                    }

                    await transition.AfterExitAsync();
                    await UniTask.Yield();

                    currentStage = createFunc.Invoke();
                    currentStage.Init();

                    await transition.BeforeEnterAsync();
                    transition.ProgressStart = 0.5f;
                    await currentStage.OnEnterAsync(transition.Parameter, transition);
                    await transition.AfterEnterAsync();
                }
                catch (Exception exception)
                {
                    Reset();
                    tcs.TrySetException(exception);
                    return;
                }

                Reset();
                tcs.TrySetResult();
                Log.Info($"[Spark.Framework]Stage 切换完成：{sourceType?.NiceName() ?? "无"} -> {targetType.NiceName()}");
                OnStageChanged?.Invoke(new StageSwitchedArgs(sourceType, targetType));
            }

            void Reset()
            {
                switchTcs = null;
                targetStageType = null;
            }
        }

        private void ReleaseStage()
        {
            if (currentStage == null)
                return;

            currentStage.Dispose();
            currentStage = null;
        }
    }
}
