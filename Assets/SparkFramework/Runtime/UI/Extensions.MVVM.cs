using System;
using Spark.Runtime.UI.MVVM;
using ObservableCollections;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Spark.Runtime.UI
{
    /// <summary>
    /// 常用组件的快捷扩展方法，reset 为 true 时重置会写入默认值
    /// </summary>
    public static class Extensions
    {
        public static IWriteBindingTarget<bool> ActiveSelf(this GameObject gameObject, bool reset = false)
        {
            return BindingTarget.Create<bool, GameObject>(gameObject, static (value, state) => state.SetActive(value), reset);
        }

        public static IWriteBindingTarget<bool> Enabled(this Behaviour behaviour, bool reset = false)
        {
            return BindingTarget.Create<bool, Behaviour>(behaviour, static (value, state) => state.enabled = value, reset);
        }

        public static IWriteBindingTarget<Vector3> LocalScale(this Transform transform, bool reset = false)
        {
            return BindingTarget.Create<Vector3, Transform>(transform, static (value, state) => state.localScale = value, reset);
        }

        public static IWriteBindingTarget<Vector2> AnchoredPosition(this RectTransform transform, bool reset = false)
        {
            return BindingTarget.Create<Vector2, RectTransform>(transform, static (value, state) => state.anchoredPosition = value, reset);
        }

        public static IWriteBindingTarget<Vector2> SizeDelta(this RectTransform transform, bool reset = false)
        {
            return BindingTarget.Create<Vector2, RectTransform>(transform, static (value, state) => state.sizeDelta = value, reset);
        }

        public static IWriteBindingTarget<float> Alpha(this CanvasGroup canvasGroup, bool reset = false)
        {
            return BindingTarget.Create<float, CanvasGroup>(canvasGroup, static (value, state) => state.alpha = value, reset);
        }

        public static IWriteBindingTarget<bool> Interactable(this CanvasGroup canvasGroup, bool reset = false)
        {
            return BindingTarget.Create<bool, CanvasGroup>(canvasGroup, static (value, state) => state.interactable = value, reset);
        }

        public static IWriteBindingTarget<bool> BlocksRaycasts(this CanvasGroup canvasGroup, bool reset = false)
        {
            return BindingTarget.Create<bool, CanvasGroup>(canvasGroup, static (value, state) => state.blocksRaycasts = value, reset);
        }

        public static IWriteBindingTarget<Color> Color(this Graphic graphic, bool reset = false)
        {
            return BindingTarget.Create<Color, Graphic>(graphic, static (value, state) => state.color = value, reset);
        }

        public static IWriteBindingTarget<bool> RaycastTarget(this Graphic graphic, bool reset = false)
        {
            return BindingTarget.Create<bool, Graphic>(graphic, static (value, state) => state.raycastTarget = value, reset);
        }

        public static IWriteBindingTarget<bool> Interactable(this Selectable selectable, bool reset = false)
        {
            return BindingTarget.Create<bool, Selectable>(selectable, static (value, state) => state.interactable = value, reset);
        }

        public static IWriteBindingTarget<string> Text(this Text text, bool reset = false)
        {
            return BindingTarget.Create<string, Text>(text, static (value, state) => state.text = value, reset);
        }

        public static IWriteBindingTarget<int> FontSize(this Text text, bool reset = false)
        {
            return BindingTarget.Create<int, Text>(text, static (value, state) => state.fontSize = value, reset);
        }

        public static IWriteBindingTarget<Sprite> Sprite(this Image image, bool reset = false)
        {
            return BindingTarget.Create<Sprite, Image>(image, static (value, state) => state.sprite = value, reset);
        }

        public static IWriteBindingTarget<float> FillAmount(this Image image, bool reset = false)
        {
            return BindingTarget.Create<float, Image>(image, static (value, state) => state.fillAmount = value, reset);
        }

        public static IWriteBindingTarget<Texture> Texture(this RawImage image, bool reset = false)
        {
            return BindingTarget.Create<Texture, RawImage>(image, static (value, state) => state.texture = value, reset);
        }

        public static IWriteBindingTarget<Rect> UvRect(this RawImage image, bool reset = false)
        {
            return BindingTarget.Create<Rect, RawImage>(image, static (value, state) => state.uvRect = value, reset);
        }

        public static IBindingEvent<Unit> OnClick(this Button button)
        {
            return BindingTarget.Event(button.onClick.AsObservable());
        }

        public static IPropertyBindingTarget<bool> IsOn(this Toggle toggle, bool reset = false)
        {
            return BindingTarget.Create<bool, Toggle>(toggle, static (value, state) => state.SetIsOnWithoutNotify(value), toggle.onValueChanged.AsObservable(), reset);
        }

        public static IBindingEvent<bool> OnValueChanged(this Toggle toggle)
        {
            return BindingTarget.Event(toggle.onValueChanged.AsObservable());
        }

        public static IPropertyBindingTarget<float> Value(this Slider slider, bool reset = false)
        {
            return BindingTarget.Create<float, Slider>(slider, static (value, state) => state.SetValueWithoutNotify(value), slider.onValueChanged.AsObservable(), reset);
        }

        public static IBindingEvent<float> OnValueChanged(this Slider slider)
        {
            return BindingTarget.Event(slider.onValueChanged.AsObservable());
        }

        public static IPropertyBindingTarget<float> Value(this Scrollbar scrollbar, bool reset = false)
        {
            return BindingTarget.Create<float, Scrollbar>(scrollbar, static (value, state) => state.SetValueWithoutNotify(value), scrollbar.onValueChanged.AsObservable(), reset);
        }

        public static IBindingEvent<float> OnValueChanged(this Scrollbar scrollbar)
        {
            return BindingTarget.Event(scrollbar.onValueChanged.AsObservable());
        }

        public static IPropertyBindingTarget<int> Value(this Dropdown dropdown, bool reset = false)
        {
            return BindingTarget.Create<int, Dropdown>(dropdown, static (value, state) => state.SetValueWithoutNotify(value), dropdown.onValueChanged.AsObservable(), reset);
        }

        public static IBindingEvent<int> OnValueChanged(this Dropdown dropdown)
        {
            return BindingTarget.Event(dropdown.onValueChanged.AsObservable());
        }

        public static IPropertyBindingTarget<string> Text(this InputField inputField, bool reset = false)
        {
            return BindingTarget.Create<string, InputField>(inputField, static (value, state) => state.SetTextWithoutNotify(value), inputField.onValueChanged.AsObservable(), reset);
        }

        public static IWriteBindingTarget<bool> ReadOnly(this InputField inputField, bool reset = false)
        {
            return BindingTarget.Create<bool, InputField>(inputField, static (value, state) => state.readOnly = value, reset);
        }

        public static IBindingEvent<string> OnValueChanged(this InputField inputField)
        {
            return BindingTarget.Event(inputField.onValueChanged.AsObservable());
        }

        public static IBindingEvent<string> OnEndEdit(this InputField inputField)
        {
            return BindingTarget.Event(inputField.onEndEdit.AsObservable());
        }

        public static IBindingEvent<Vector2> OnValueChanged(this ScrollRect scrollRect)
        {
            return BindingTarget.Event(scrollRect.onValueChanged.AsObservable());
        }

        public static IWriteBindingTarget<string> Text(this TMP_Text text, bool reset = false)
        {
            return BindingTarget.Create<string, TMP_Text>(text, static (value, state) => state.text = value, reset);
        }

        public static IWriteBindingTarget<float> FontSize(this TMP_Text text, bool reset = false)
        {
            return BindingTarget.Create<float, TMP_Text>(text, static (value, state) => state.fontSize = value, reset);
        }

        public static IPropertyBindingTarget<int> Value(this TMP_Dropdown dropdown, bool reset = false)
        {
            return BindingTarget.Create<int, TMP_Dropdown>(dropdown, static (value, state) => state.SetValueWithoutNotify(value), dropdown.onValueChanged.AsObservable(), reset);
        }

        public static IBindingEvent<int> OnValueChanged(this TMP_Dropdown dropdown)
        {
            return BindingTarget.Event(dropdown.onValueChanged.AsObservable());
        }

        public static IPropertyBindingTarget<string> Text(this TMP_InputField inputField, bool reset = false)
        {
            return BindingTarget.Create<string, TMP_InputField>(inputField, static (value, state) => state.SetTextWithoutNotify(value), inputField.onValueChanged.AsObservable(), reset);
        }

        public static IWriteBindingTarget<bool> ReadOnly(this TMP_InputField inputField, bool reset = false)
        {
            return BindingTarget.Create<bool, TMP_InputField>(inputField, static (value, state) => state.readOnly = value, reset);
        }

        public static IBindingEvent<string> OnValueChanged(this TMP_InputField inputField)
        {
            return BindingTarget.Event(inputField.onValueChanged.AsObservable());
        }

        public static IBindingEvent<string> OnEndEdit(this TMP_InputField inputField)
        {
            return BindingTarget.Event(inputField.onEndEdit.AsObservable());
        }

        public static IBindingEvent<string> OnSubmit(this TMP_InputField inputField)
        {
            return BindingTarget.Event(inputField.onSubmit.AsObservable());
        }

        /// <summary>
        /// 列表数据源：写入时绑定，置空时解绑；VM 属性需为 IReadOnlyObservableList 类型，或显式指定 Source 的泛型参数
        /// </summary>
        public static IWriteBindingTarget<IReadOnlyObservableList<TItem>> ItemsSource<TItem>(this UIList list) where TItem : class
        {
            return BindingTarget.Create<IReadOnlyObservableList<TItem>, UIList>(list, static (source, state) =>
            {
                if (source == null)
                    state.Unbind();
                else
                    state.Bind(source);
            }, true);
        }

        /// <summary>
        /// 循环列表数据源：写入时绑定，置空时解绑；参数同 LoopList.Bind，VM 属性需为 IReadOnlyObservableList 类型，或显式指定 Source 的泛型参数
        /// </summary>
        public static IWriteBindingTarget<IReadOnlyObservableList<TItem>> ItemsSource<TItem>(this LoopList list, Func<TItem, int, int> templateSelector = null, Func<TItem, int, float> sizeProvider = null) where TItem : class
        {
            return BindingTarget.Create<IReadOnlyObservableList<TItem>, (LoopList List, Func<TItem, int, int> TemplateSelector, Func<TItem, int, float> SizeProvider)>((list, templateSelector, sizeProvider), static (source, state) =>
            {
                if (source == null)
                    state.List.Unbind();
                else
                    state.List.Bind(source, state.TemplateSelector, state.SizeProvider);
            }, true);
        }
    }
}
