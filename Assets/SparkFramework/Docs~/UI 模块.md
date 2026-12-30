# UI 模块

按类型打开、关闭界面，管理界面层级、焦点、动画、遮罩和子 Widget，关闭后回收界面实例。

## 核心代码

可按需阅读以下文件，API 的参数和行为以代码为准。路径相对框架根目录。

- `Runtime/UI/IUIModule.cs`：打开、关闭、查询界面。
- `Runtime/UI/UIView/UIElement.cs`：界面与 Widget 的共同基类，管理子 Widget。
- `Runtime/UI/UIView/UIView.cs`：界面基类及生命周期回调，不参与焦点，适合 HUD。
- `Runtime/UI/UIView/UIWindow.cs`：窗口基类，参与焦点，支持动画和安全区。
- `Runtime/UI/UIView/UIPopup.cs`：弹窗基类，支持背景遮罩。
- `Runtime/UI/UIView/UIWidget.cs`：局部 UI 基类，由界面或其他 Widget 管理。
- `Runtime/UI/EUILayer.cs`：界面层级。
- `Runtime/UI/UIAnimationClip.cs`：打开关闭动画片段基类。

## 渲染相机

UI 根 Canvas 默认为 Screen Space - Overlay，可指定渲染模式：

```csharp
UIModule.BindCamera(camera); // 切换为 Camera 模式
UIModule.BindCamera(null);   // 恢复 Overlay 模式
```

## 注意事项

- 预制体文件名必须与界面类名一致，模块以类名作为 YooAsset 地址加载界面。
- 界面关闭后实例可能被池化复用，`OnInit` 只调用一次。
- 只有 `UIWindow` 和 `UIPopup` 参与顶层和焦点判定。
