using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spark.Editor.Settings
{
    /// <summary>
    /// 在配置面板内确认删除界面及其挂载脚本。
    /// </summary>
    internal static class DeleteViewDialog
    {
        public static void Open(VisualElement host, string prefabPath, bool hasScript, Action<bool> confirm)
        {
            var previousFocus = host.focusController.focusedElement;
            var backdrop = new VisualElement();
            backdrop.AddToClassList("spark-delete-backdrop");

            var dialog = new VisualElement();
            dialog.AddToClassList("spark-delete-dialog");
            backdrop.Add(dialog);

            var titleBar = new VisualElement();
            titleBar.AddToClassList("spark-delete-dialog__titlebar");
            dialog.Add(titleBar);

            var title = new Label("删除界面");
            title.AddToClassList("spark-dialog__title");
            titleBar.Add(title);

            var closeButton = new Button(Close) { text = "×", tooltip = "关闭" };
            closeButton.AddToClassList("spark-delete-dialog__close");
            titleBar.Add(closeButton);

            var body = new VisualElement();
            body.AddToClassList("spark-delete-dialog__body");
            dialog.Add(body);

            var message = new Label($"确定删除预制体？\n{prefabPath}");
            message.AddToClassList("spark-delete-dialog__message");
            body.Add(message);

            var scriptToggle = new Toggle { text = "同时删除挂载脚本" };
            scriptToggle.AddToClassList("spark-delete-dialog__option");
            scriptToggle.SetEnabled(hasScript);
            body.Add(scriptToggle);

            var buttons = new VisualElement();
            buttons.AddToClassList("spark-delete-dialog__actions");
            body.Add(buttons);

            var deleteButton = new Button(() =>
            {
                var deleteScript = scriptToggle.value;
                Close();
                confirm.Invoke(deleteScript);
            }) { text = "删除" };
            deleteButton.AddToClassList("spark-dialog__button");
            deleteButton.AddToClassList("spark-delete-dialog__confirm");
            buttons.Add(deleteButton);

            var cancelButton = new Button(Close) { text = "取消" };
            cancelButton.AddToClassList("spark-dialog__button");
            buttons.Add(cancelButton);

            backdrop.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.target == backdrop)
                    evt.PreventDefault();
            });
            backdrop.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Escape)
                {
                    evt.StopImmediatePropagation();
                    evt.PreventDefault();
                    Close();
                }
                else if (evt.keyCode == KeyCode.Tab)
                {
                    if (evt.shiftKey && evt.target == closeButton)
                        cancelButton.Focus();
                    else if (evt.shiftKey == false && evt.target == cancelButton)
                        closeButton.Focus();
                    else
                        return;

                    evt.StopImmediatePropagation();
                    evt.PreventDefault();
                }
            }, TrickleDown.TrickleDown);

            host.Add(backdrop);
            cancelButton.Focus();

            void Close()
            {
                backdrop.RemoveFromHierarchy();
                previousFocus?.Focus();
            }
        }
    }
}
