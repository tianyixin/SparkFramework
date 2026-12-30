using Spark.Runtime.Extensions;
using Spark.Runtime.Logger;
using UnityEngine;
using UnityEngine.UI;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 弹窗背景遮罩，可配置点击关闭弹窗
    /// </summary>
    [DisallowMultipleComponent]
    public class PopupMask : MonoBehaviour
    {
        [SerializeField] private GameObject maskObj;
        [SerializeField] private bool closePopup;
        [SerializeField] private Color bgColor = Color.black;
        [Range(0f, 1f), SerializeField] internal float alpha = 0.5f;

        private Image maskBg;
        private Button button;
        private UIWindow window;

        private void Awake()
        {
            if (maskObj == null)
            {
                Log.Error($"[Spark.UI]未设置遮罩对象：{name}", this);
                return;
            }

            RefreshReferences();
            button.onClick.AddListener(OnClick);
        }

        internal void SetVisible(bool visible)
        {
            SetAlpha(visible ? alpha : 0f);
        }

        private void OnClick()
        {
            if (closePopup == false)
                return;

            window.Close();
        }

        private void SetAlpha(float value)
        {
            maskBg.color = new Color(bgColor.r, bgColor.g, bgColor.b, value);
        }

        private void RefreshReferences()
        {
            window = GetComponentInParent<UIWindow>(true);
            maskBg = maskObj.GetComponentInChildren<Image>(true);
            button = maskObj.GetComponentInChildren<Button>(true);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (maskObj == null)
                return;

            RefreshReferences();
            SetAlpha(alpha);
        }
#endif
    }
}