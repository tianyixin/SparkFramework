using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 界面动画片段，在 UIAnimation 中以 SerializeReference 配置
    /// </summary>
    [Serializable]
    public abstract class UIAnimationClip
    {
        protected RectTransform target;

        internal void SetTarget(RectTransform target)
        {
            this.target = target;
        }

        /// <summary>
        /// 播放动画
        /// </summary>
        protected internal abstract UniTask PlayAsync(CancellationToken cancellationToken);

        /// <summary>
        /// 立即跳到动画结束状态
        /// </summary>
        protected internal abstract void Complete();
    }
}