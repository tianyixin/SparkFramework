# SparkFramework

现代化、轻量高效、开箱即用的 Unity 客户端框架，面向中小型商业游戏和独立游戏。

基于 YooAsset、UniTask、R3 等技术栈搭建，覆盖 UI、资源、热更新、事件、对象池、存档、声音、流程管理等核心模块，让业务开发专注于玩法本身。

- **Unity 版本**：2022.3 LTS
- **目标平台**：PC / Android / iOS / WebGL

## 亮点

- **响应式 UI 框架**：基于 R3 构建强类型的 MVVM 架构，支持单向、双向与命令绑定，实现界面与业务逻辑解耦。
- **循环复用列表**：绑定可观察集合即可使用，支持多模板、网格、变尺寸、跳转定位、聊天跟随和无限循环。
- **资源热更新**：基于 YooAsset 构建资源更新流程，支持多资源包管理、增量更新与资源加密。
- **业务无感知对象池**：对象池与资源实例化流程深度整合，对业务层透明，具备预热、闲置淘汰和空闲池自动释放能力。
- **资源与作用域管理**：采用租约模型管理资源生命周期，资源、订阅与异步任务可随所属作用域自动释放。
- **面向 AI 协作的框架设计**：内置分层的 AI 协作规范与模块知识库，支持上下文按需加载，保障 AI 生成代码的质量与架构一致性。

## 核心模块

| 模块 | 说明 | 文档 |
| --- | --- | --- |
| 框架核心 | 模块注册与获取、应用级事件、帧循环 | [框架模块](<Assets/SparkFramework/Docs~/框架模块.md>) |
| Stage 流程 | 游戏顶层流程切换、过渡表现、加载进度 | [Stage 流程](<Assets/SparkFramework/Docs~/Stage 流程.md>) |
| UI | 界面、弹窗、Widget、层级、焦点与动画 | [UI 模块](<Assets/SparkFramework/Docs~/UI 模块.md>) |
| MVVM | ViewModel 与控件的数据绑定和命令绑定 | [UI MVVM 数据绑定](<Assets/SparkFramework/Docs~/UI MVVM 数据绑定.md>) |
| 列表 | 循环复用列表和轻量的原生布局列表 | [循环复用列表](<Assets/SparkFramework/Docs~/UI 循环复用列表.md>) · [简易列表](<Assets/SparkFramework/Docs~/UI 简易列表.md>) |
| 资源 | 资源包初始化与更新、资源和场景加载、预制体实例化 | [资源模块](<Assets/SparkFramework/Docs~/资源模块.md>) |
| 对象池 | C# 对象池和 GameObject 池 | [对象池模块](<Assets/SparkFramework/Docs~/对象池模块.md>) |
| 事件 | 类型安全的全局和局部事件 | [事件模块](<Assets/SparkFramework/Docs~/事件模块.md>) |
| 定时器 | 按秒或按帧的延迟、重复、限次回调 | [定时器模块](<Assets/SparkFramework/Docs~/定时器模块.md>) |
| 声音 | 2D / 3D 播放，分组控制音量、静音和暂停 | [声音模块](<Assets/SparkFramework/Docs~/声音模块.md>) |
| 存档与设置 | 多槽位、多账号、版本迁移、加密，全局键值设置 | [存档和设置模块](<Assets/SparkFramework/Docs~/存档和设置模块.md>) |

模块之间如何配合、业务代码如何组织，见[业务架构](<Assets/SparkFramework/Docs~/业务架构.md>)。

## 代码示例

打开界面时只传必要的参数，参数是纯数据类；ViewModel 由界面自己创建和释放：

```csharp
// 打开参数
public sealed class BuyItemArgs
{
    public int ItemId { get; init; }
}

public sealed class BuyItemVM : IDisposable
{
    public int ItemId { get; }
    public ReactiveProperty<int> Count { get; } = new ReactiveProperty<int>(1);
    public ReactiveCommand AddCommand { get; } = new ReactiveCommand();

    public BuyItemVM(int itemId)
    {
        ItemId = itemId;
        AddCommand.Subscribe(_ => Count.Value++);
    }

    public void Dispose()
    {
        AddCommand.Dispose();
        Count.Dispose();
    }
}

public sealed class BuyItemWindow : UIWindow<BuyItemVM>
{
    [SerializeField] private TMP_Text countText;
    [SerializeField] private Button addButton;

    private BuyItemVM viewModel;

    protected override void OnInit()
    {
        // 绑定只声明一次
        Bindings.Source(vm => vm.Count.Select(count => count.ToString())).Bind(countText.Text()).OneWay();
        Bindings.Source(vm => vm.AddCommand).Bind(addButton.OnClick()).Command();
    }

    protected override void OnOpen(object data)
    {
        var args = (BuyItemArgs)data;
        viewModel = new BuyItemVM(args.ItemId);
        Bindings.DataContext = viewModel;
    }

    protected override void OnClosed()
    {
        viewModel.Dispose();
    }

    protected override void OnDispose()
    {
    }
}
```

```csharp
await Framework.Get<IUIModule>().OpenAsync<BuyItemWindow>(new BuyItemArgs { ItemId = 1001 });
```

## 快速开始

**浏览或开发框架**：克隆本仓库，用 Unity 2022.3 打开。首次打开需要联网下载依赖。

**接入自己的项目**：在 `Packages/manifest.json` 中添加 PrimeTween，再把 [`Tools/Editor/SparkInstaller.cs`](Tools/Editor/SparkInstaller.cs) 放入项目的 `Assets/Editor/`，点击菜单 `[Spark-Framework]/安装框架`。完整步骤见[框架接入新项目](<Assets/Docs~/框架接入新项目.md>)。

> 资源加密的默认密钥写在 [`DefaultResourceCipher.cs`](Assets/SparkFramework/Runtime/Utility/Cryptography/DefaultResourceCipher.cs) 中，是公开的。正式项目请实现自己的加解密器。

## 目录结构

```text
Assets/SparkFramework/
├── Runtime/        运行时代码
├── Editor/         编辑器工具与框架配置窗口
├── Resources/      框架内置预制体
└── Docs~/          模块文档
Tools/Editor/       框架安装与更新脚本
Packages/           第三方依赖
```

## 第三方依赖

| 依赖 | 用途 |
| --- | --- |
| [YooAsset](https://github.com/tuyoogame/YooAsset) | 资源管理与热更新 |
| [UniTask](https://github.com/Cysharp/UniTask) | 异步 |
| [R3](https://github.com/Cysharp/R3) / [ObservableCollections](https://github.com/Cysharp/ObservableCollections) | 响应式编程与可观察集合 |
| [MemoryPack](https://github.com/Cysharp/MemoryPack) | 存档序列化 |
| [Luban](https://github.com/focus-creative-games/luban_unity) | 配置表 |
| [PrimeTween](https://github.com/KyryloKuzyk/PrimeTween) | 缓动动画，通过 npm 安装 |
| [LoopScrollRect](https://github.com/qiankanglai/LoopScrollRect) | 循环列表底层滚动组件 |
| [NuGetForUnity](https://github.com/GlitchEnzo/NuGetForUnity) | NuGet 包管理 |

各依赖遵循其自身的许可证，见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

## 许可证

框架代码采用 [MIT](LICENSE) 许可证，第三方依赖除外。
