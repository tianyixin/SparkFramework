# UI 数据绑定

基于 R3 的 MVVM 绑定，在界面中声明 ViewModel 与控件之间的单向、双向、命令和事件绑定。

## 核心代码

可按需阅读以下文件，API 的参数和行为以代码为准。路径相对框架根目录。

- `Runtime/UI/MVVM/BindingScope.cs`：绑定作用域，声明绑定源并管理数据上下文，带 ViewModel 的界面通过 `Bindings` 访问。
- `Runtime/UI/MVVM/ValueBindingSource.cs`：普通值绑定源。
- `Runtime/UI/MVVM/ObservableBindingSource.cs`：数据流和只读响应式属性绑定源。
- `Runtime/UI/MVVM/PropertyBindingSource.cs`：响应式属性绑定源。
- `Runtime/UI/MVVM/CommandBindingSource.cs`：命令绑定源。
- `Runtime/UI/MVVM/BindingTarget.cs`：创建自定义绑定目标，以及双向绑定的类型转换。
- `Runtime/UI/Extensions.MVVM.cs`：常用 UGUI 和 TMP 组件的绑定目标扩展方法。

## 用法示例

```csharp
protected override void OnInit()
{
    // 打开时显示关卡标题
    Bindings.Source(vm => vm.LevelName).Bind(levelNameText.Text()).OneTime();

    // 将下载进度格式化为百分比，清空 DataContext 时清除文字
    Bindings.Source(vm => vm.DownloadProgress.Select(progress => $"{progress:P0}")).Bind(progressLabel.Text(reset: true)).OneWay();

    // 在 0～1 的滑条值和 0～100 的整数音量之间双向转换
    Bindings.Source(vm => vm.VolumePercent).Bind(volumeSlider.Value().Convert(percent => percent / 100f, value => Mathf.RoundToInt(value * 100f))).TwoWay();

    // 将输入框变化写入搜索词
    Bindings.Source(vm => vm.SearchQuery).Bind(searchInput.Text()).OneWayToSource();

    // 点击按钮执行重试
    Bindings.Source(vm => vm.RetryCommand).Bind(retryButton.OnClick()).Command();

    // 提交搜索时，将输入框发出的文字传给命令
    Bindings.Source(vm => vm.SearchCommand).Bind(searchInput.OnSubmit()).Command();

    // 点击按钮时固定传入楼层编号 3
    Bindings.Source(vm => vm.SelectFloorCommand).Bind(thirdFloorButton.OnClick()).Command(() => 3);

    // 将手柄的暂停请求包装成命令触发事件
    Bindings.Source(vm => vm.PauseCommand).Bind(BindingTarget.Event(pauseRequests)).Command();

    // 购买成功时显示提示
    Bindings.Source(vm => vm.PurchaseSucceeded).Subscribe(ShowPurchaseSuccess);

    // 双滑块价格筛选器：双向同步价格上下限，清空 DataContext 时将滑块复位到 0～1000
    Bindings.Source(vm => vm.PriceRange).Bind(priceRangeSlider.RangeValue(resetRange: new Vector2Int(0, 1000))).TwoWay();
}
```

#### 双滑块价格筛选器扩展方法示例：

用 `Vector2Int` 保存最低价和最高价。

ViewModel 提供：

- `ReactiveProperty<Vector2Int> PriceRange`

自定义控件 `PriceRangeSlider` 提供：

- `UnityEvent<Vector2Int> RangeChanged`：用户拖动滑块时发出的通知。
- `void SetRangeWithoutNotify(Vector2Int range)`：更新两个滑块的位置，不触发变化事件。

```csharp
public static class ExampleExtensions
{
    public static IPropertyBindingTarget<Vector2Int> RangeValue(this PriceRangeSlider slider, Vector2Int resetRange)
    {
        return BindingTarget.Create<Vector2Int>(slider.SetRangeWithoutNotify, slider.RangeChanged.AsObservable(), () => slider.SetRangeWithoutNotify(resetRange));
    }
}
```

## 注意事项

- 绑定在 `OnInit` 中声明一次，设置 `Bindings.DataContext` 时才连接，更换 DataContext 会自动重连全部绑定。
- 源类型决定可用的绑定方式：普通值只能 `OneTime`；`Observable` 和 `ReadOnlyReactiveProperty` 支持 `OneWay` 和 `Subscribe`；`ReactiveProperty` 支持 `OneWay`、`TwoWay`、`OneWayToSource` 和 `Subscribe`；命令只能 `Command`。
- 界面关闭、Widget 隐藏时框架会清空 DataContext；ViewModel 由界面创建和释放，框架不负责释放。
- 控件没有快捷扩展方法时可自行添加扩展，参考`Runtime/UI/Extensions.MVVM.cs`。
