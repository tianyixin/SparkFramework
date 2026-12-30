# UI 简易列表

基于原生布局的简易列表，绑定可观察集合，每条数据对应 Content 下一个真实的 Cell。布局由 Content 上的 UGUI LayoutGroup 决定，适合数量有限的简单列表、奖励图标等。

## 核心代码

可按需阅读以下文件，API 的参数和行为以代码为准。路径相对框架根目录。

- `Runtime/UI/UIList/UIList.cs`：挂在列表上的组件，在 Inspector 配置 Content 和模板，提供点击、空状态和 Cell 查询。
- `Runtime/UI/UIList/UIListCell.cs`：Cell 基类，提供数据绑定作用域和绑定生命周期。

## 预制体搭建

| 项 | 设置 |
| --- | --- |
| 布局 | Content 挂 UGUI LayoutGroup |
| 组件 | 任意节点挂 `UIList`，`content` 指向 Content；挂在 Content 上时可以留空 |
| 模板 | 拖入 `template`，可以是预制体，也可以是场景中隐藏的预制节点 |

## 用法示例

### Cell

```csharp
// 奖励图标 Cell
protected override void OnInit()
{
    // 声明一次，列表绑定和回收 Cell 时自动切换 DataContext
    Bindings.Source(vm => vm.Count.Select(count => $"x{count}")).Bind(countText.Text(reset: true)).OneWay();
    button.onClick.AddListener(NotifyClicked);
}

protected override void OnBind(RewardVM item, int index)
{
    LoadIconAsync(item).SafeForget();
}

private async UniTask LoadIconAsync(RewardVM item)
{
    // Cell 被回收时 CancellationToken 取消，不会把图标设到复用后的 Cell 上
    icon.sprite = await IconLoader.LoadAsync(item.IconId, CancellationToken);
}
```

### 绑定、点击和空状态

在 `OnInit` 中声明数据源，设置 DataContext 时自动绑定，更换 DataContext 时自动换绑，清空时回收全部 Cell。VM 的集合属性需声明为 `IReadOnlyObservableList<T>`。

```csharp
// 邮件附件界面
protected override void OnInit()
{
    Bindings.Source(vm => vm.Rewards).Bind(rewardList.ItemsSource<RewardVM>()).OneTime();

    // TItem 需与绑定的数据类型一致
    rewardList.OnItemClicked<RewardVM>().Subscribe(reward => Bindings.DataContext.ShowRewardTip(reward)).AddTo(this);

    // 未绑定时 IsEmpty 为 true
    rewardList.IsEmpty.Subscribe(emptyTip.SetActive).AddTo(this);
}
```

### 刷新指定 Cell

数据字段为响应式属性时，Cell 通过 `Bindings` 自动更新，不需要刷新。其他情况对集合中的元素赋值即可。

```csharp
// 替换指定 Cell 为新数据，Cell 会自动刷新
var newReward = new RewardVM();
viewModel.Rewards[i] = newReward;
```

### 查询 Cell

```csharp
// 领取后让 Cell 依次播放飞出动画；返回内部列表，与数据一一对应，数据变化后随之变化
var cells = rewardList.GetCells<RewardVM>();
for (var i = 0; i < cells.Count; i++)
{
    ((RewardCell)cells[i]).PlayFly(i * 0.05f);
}
```

## 注意事项

- 回收的 Cell 缓存在列表下的隐藏节点中复用，随列表一起销毁。
- Content 下的其他静态节点会排在所有 Cell 之后。
