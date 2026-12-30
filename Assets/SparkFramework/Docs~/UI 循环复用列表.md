# UI 循环复用列表

基于 LoopScrollRect 的循环列表，绑定可观察集合，只创建可见范围内的 Cell 并复用。支持多模板、网格、变尺寸、跳转定位、聊天跟随和无限循环。

## 核心代码

可按需阅读以下文件，API 的参数和行为以代码为准。路径相对框架根目录。

- `Runtime/UI/LoopList/LoopList.cs`：挂在列表上的组件，在 Inspector 配置模板和选项，提供点击、空状态、未读数、Cell 查询和跳转。
- `Runtime/UI/LoopList/LoopListCell.cs`：Cell 基类，提供数据绑定作用域和绑定生命周期。
- `Runtime/UI/LoopList/LoopListVerticalRect.cs`、`LoopListHorizontalRect.cs`：纵向、横向滚动组件。
- `Runtime/UI/LoopList/ELoopListSizeMode.cs`：Cell 尺寸来源。
- `Runtime/UI/LoopList/ELoopListAlign.cs`：跳转时的对齐位置。

## 预制体搭建

| 项 | 设置 |
| --- | --- |
| 滚动组件 | 挂 `LoopListVerticalRect` 或 `LoopListHorizontalRect`，同一节点挂 `LoopList` |
| 模板 | 拖入 `LoopList` 的 `templates`，不能放在 Content 下；列表中的索引就是 `templateSelector` 的返回值 |
| 网格 | Content 挂 `GridLayoutGroup`；纵向列表用 `FixedColumnCount`、`Start Axis` 为 `Horizontal`，横向列表用 `FixedRowCount`、`Start Axis` 为 `Vertical`，`Start Axis` 不符时绑定抛出异常 |
| 尺寸 | `sizeMode` 选择 `Fixed(默认)`、`Provided` 或 `Auto`；网格固定使用 `cellSize`，不受 `sizeMode` 影响 |
| 聊天 | 开启 `followNewest`；`reverseDirection` 决定最新端：开启时为末项（Content 锚定底部或右侧），关闭时为 0 号项 |
| 轮播 | 开启 `infinite` |

## 用法示例

### Cell

```csharp
// 背包物品 Cell
protected override void OnInit()
{
    // 声明一次，列表绑定和回收 Cell 时自动切换 DataContext
    Bindings.Source(vm => vm.Count.Select(count => count.ToString())).Bind(countText.Text(reset: true)).OneWay();
    Bindings.Source(vm => vm.IsSelected).Bind(selectedMark.ActiveSelf(reset: true)).OneWay();
    button.onClick.AddListener(NotifyClicked);
}

protected override void OnBind(ItemVM item, int index)
{
    LoadIconAsync(item).SafeForget();
}

private async UniTask LoadIconAsync(ItemVM item)
{
    // Cell 被回收时 CancellationToken 取消，不会把图标设到复用后的 Cell 上
    icon.sprite = await IconLoader.LoadAsync(item.IconId, CancellationToken);
}
```

### 绑定、点击和空状态

在 `OnInit` 中声明数据源，设置 DataContext 时自动绑定，更换 DataContext 时自动换绑，清空时回收全部 Cell。VM 的集合属性需声明为 `IReadOnlyObservableList<T>`。

```csharp
// 背包界面
protected override void OnInit()
{
    Bindings.Source(vm => vm.Items).Bind(bagList.ItemsSource<ItemVM>()).OneTime();

    // 选中逻辑由 ViewModel 维护；TItem 需与绑定的数据类型一致
    bagList.OnItemClicked<ItemVM>().Subscribe(item => Bindings.DataContext.Select(item)).AddTo(this);

    // 未绑定时 IsEmpty 为 true
    bagList.IsEmpty.Subscribe(emptyTip.SetActive).AddTo(this);
}
```

### 多模板

```csharp
// 排行榜前三名使用 1 号模板，其余使用 0 号模板
Bindings.Source(vm => vm.Ranks).Bind(rankList.ItemsSource<RankVM>((entry, index) => index < 3 ? 1 : 0)).OneTime();
```

### Provided 尺寸

```csharp
// 任务界面：尺寸由数据决定
Bindings.Source(vm => vm.Quests).Bind(questList.ItemsSource<QuestVM>(sizeProvider: (quest, index) => quest.IsExpanded ? 240f : 100f)).OneTime();

// 任务 Cell：点击展开详情，修改数据后通知列表重新取尺寸
expandButton.onClick.AddListener(() =>
{
    Item.IsExpanded = Item.IsExpanded == false;
    NotifySizeChanged();
});
```

### Auto 尺寸

`sizeMode` 选择 `Auto`，Cell 使用 `ContentSizeFitter` 或布局组件自适应文本，绑定数据后由列表测量尺寸，不需要额外代码。

```csharp
// 聊天 Cell：消息被撤回后文字变短，绑定更新文字后通知列表重新测量；绑定时的初始推送会被忽略
Bindings.Source(vm => vm.IsRecalled).Subscribe(_ => NotifySizeChanged());
```

### 刷新指定 Cell

数据字段为响应式属性时，Cell 通过 `Bindings` 自动更新，不需要刷新。其他情况对集合中的元素赋值即可。

```csharp
// 替换指定 Cell 为新数据，Cell 会自动刷新
var newReward = new RewardVM();
viewModel.Rewards[i] = newReward;
```

不在可见范围内的项不会创建 Cell，滚入视口时按最新数据绑定；模板或尺寸因此改变时自动重填并保持滚动位置。

### 跳转定位

```csharp
// 打开排行榜时把自己的排名放在视口中间；设置 DataContext 后列表已绑定
Bindings.DataContext = viewModel;
rankList.JumpTo(viewModel.MyRankIndex, ELoopListAlign.Center);

// 引导时滚动到指定任务，并在顶部留出 20 像素
await questList.ScrollToAsync(questIndex, ELoopListAlign.Start, 0.3f, offset: -20f, cancellationToken: CancellationToken);
```

### 查询 Cell

```csharp
// 新手引导：定位后高亮指定的 Cell
shopList.JumpTo(index, ELoopListAlign.Center);
if (shopList.TryGetCell<GoodsVM>(index, out var cell))
    guide.Highlight((RectTransform)cell.transform);

// 打开时让已创建的 Cell 依次播放入场动画
var cells = bagList.GetCells<ItemVM>();
for (var i = 0; i < cells.Count; i++)
{
    ((BagItemCell)cells[i]).PlayEnter(i * 0.05f);
}
```

### 聊天：跟随最新消息和未读数

预制体开启 `reverseDirection` 和 `followNewest`，新消息追加到末尾。

```csharp
protected override void OnInit()
{
    // 自己和对方的消息使用不同的气泡模板
    Bindings.Source(vm => vm.Messages).Bind(chatList.ItemsSource<MessageVM>((message, index) => message.IsSelf ? 1 : 0)).OneTime();
    newMessageButton.onClick.AddListener(OnNewMessageClick);

    // 停在底部时新消息自动露出，翻看历史时累计未读；换绑或解绑时清零
    chatList.UnreadCount.Subscribe(count =>
    {
        newMessageButton.gameObject.SetActive(count > 0);
        newMessageText.text = $"↓ {count} 条新消息";
    }).AddTo(this);
}

private void OnNewMessageClick()
{
    chatList.ScrollToNewestAsync(0.2f, cancellationToken: CancellationToken).SafeForget();
}
```

### 聊天：加载历史时保持位置

```csharp
// 上拉到顶部时加载更早的消息，插入到头部后画面不跳
viewModel.Messages.InsertRange(0, history);

// 消息超过上限时删除最早的消息，同样保持当前位置
if (viewModel.Messages.Count > MaxMessageCount)
    viewModel.Messages.RemoveRange(0, viewModel.Messages.Count - MaxMessageCount);
```

### 无限循环

预制体开启 `infinite`，首页 Banner 首尾相接轮播。

```csharp
private async UniTask AutoPlayAsync()
{
    var index = 0;
    while (true)
    {
        await UniTask.Delay(TimeSpan.FromSeconds(3), cancellationToken: CancellationToken);

        // 无限循环时就近滚动，从末项到 0 号项只前进一格；被拖拽打断时继续下一轮
        index = (index + 1) % viewModel.Banners.Count;
        await bannerList.ScrollToAsync(index, ELoopListAlign.Center, 0.5f, cancellationToken: CancellationToken).SuppressCancellationThrow();
    }
}
```

## 注意事项

- 数据增删、移动或整体刷新后列表自动保持当前滚动位置，不需要手动记录和恢复。
- `NotifySizeChanged` 只在 `Provided` 和 `Auto` 模式下生效，`Fixed` 模式和网格下调用无效。
- 无限循环只支持单列，Content 挂 `GridLayoutGroup` 时绑定抛出异常；开启后 `followNewest` 无效，滚动条不显示比例。