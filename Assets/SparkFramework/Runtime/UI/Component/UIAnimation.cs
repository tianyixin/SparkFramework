using Spark.Runtime.Logger;
using UnityEngine;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 窗口的打开和关闭动画配置
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UIAnimation : MonoBehaviour
    {
        [SerializeField] private RectTransform target;

        [SerializeReference] private UIAnimationClip openAnimation;
        [SerializeReference] private UIAnimationClip closeAnimation;

        public UIAnimationClip OpenAnimation => openAnimation;
        public UIAnimationClip CloseAnimation => closeAnimation;

        private void Awake()
        {
            if (target == null)
            {
                Log.Error($"[Spark.UI]UI 动画未设置目标：{name}", this);
                return;
            }

            openAnimation?.SetTarget(target);
            closeAnimation?.SetTarget(target);
        }
    }
}