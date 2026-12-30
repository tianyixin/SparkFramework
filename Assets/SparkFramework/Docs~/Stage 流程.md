# Stage 流程

以 Stage 划分游戏的顶层流程，同一时间只有一个 Stage 处于活动状态，切换过程可通过 Transition 定制表现、传参和上报进度。

## 核心代码

可按需阅读以下文件，API 的参数和行为以代码为准。路径相对框架根目录。

- `Runtime/Core/GameRuntime/Stage.cs`：Stage 基类及生命周期回调，提供随 Stage 释放的 `DisposableBag` 和 `CancellationToken`。
- `Runtime/Core/GameRuntime/Transition.cs`：切换过程基类，提供切换各阶段的钩子和总进度回调。
- `Runtime/Core/Framework.Stage.cs`：发起 Stage 切换、查询当前 Stage。

## 注意事项

- 启动 Stage 由 `FrameworkSettings` 中的启动 Stage 类型指定，Stage 必须有无参构造。
- Transition 的参数同时传给旧 Stage 的退出和新 Stage 的进入。
- Stage 内上报的 0~1 进度，退出时映射为总进度的前半段，进入时映射为后半段。