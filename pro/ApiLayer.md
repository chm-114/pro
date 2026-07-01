ApiLayer 使用说明（简要）

概述
- ApiLayer 提供本地进程内的静态方法，封装了 SensorApplication 与 DigitalIOManager 的常用控制与状态读取。适合上位机 GUI 在同一进程或通过托管调用时使用。

初始化
- 在程序入口已自动调用：ApiLayer.Initialize(app, ioManager)
- 如果需要在其他上下文初始化，调用：ApiLayer.Initialize(SensorApplication app, DigitalIOManager ioManager)

可设置的变量（GUI 可写）
- SetAxialLimits(double lower, double upper)
  - 作用：设置轴向下限与上限
- SetNormalLimits(double lower, double upper)
  - 作用：设置法向下限与上限
- SetPollingInterval(int ms)
  - 作用：设置轮询间隔（毫秒）
- SetY2Delay(int ms)
  - 作用：设置 Y2（DO2）置位延迟（毫秒），同时也会设置 DO1 的持续时间为相同值

触发命令（对应 GUI 按钮）
- CommandStart()
  - 启动 DI/DO 轮询线程（等同于控制台 start）
- CommandStop()
  - 停止轮询线程（等同于控制台 stop）
- CommandRun() -> (bool Axial, bool Normal)
  - 执行单步 run（等同于控制台 run），返回轴向与法向的判断布尔值
- CommandCalibrate()
  - 执行校准（等同于控制台 j）

触发失败输出（可选）
- DigitalIOManager 内置 TriggerFailOutputs()。ApiLayer 的 CommandRun/CommandCalibrate 在失败或异常时会调用 ioManager.TriggerFailOutputs()。
- GUI 也可以直接通过 ioManager 调用 TriggerFailOutputs（如果持有 ioManager 实例）。

可读取的变量（GUI 可读）
- GetStatus() -> object
  - 返回匿名对象包含以下字段（示例）：
	- AxialUpper, AxialLower, NormalUpper, NormalLower
	- PollingIntervalMs, Y2DelayMs
	- AxialOffset, NormalOffset
	- AxialRaw, AxialMm, AxialDisplacement, AxialConclusion
	- NormalRaw, NormalMm, NormalDisplacement, NormalConclusion
	- OverallResult
	- PollingRunning
- GetStatusJson() -> string
  - 返回与 GetStatus 等效的 JSON 字符串，便于 GUI 或前端解析

示例（C# 调用）
- 设置轴向阈值并启动轮询：
  ApiLayer.SetAxialLimits(-5.0, 5.0);
  ApiLayer.CommandStart();

- 单步运行并读取结果：
  var (axial, normal) = ApiLayer.CommandRun();

- 读取状态 JSON：
  string json = ApiLayer.GetStatusJson();

注意事项
- ApiLayer 运行在同一进程内，调用方需确保与主程序在同一 AppDomain / 进程中。若需要通过 IPC/网络调用，请在 GUI 端增加中间件（例如本地 HTTP 或命名管道）来转发调用。
- 对于实时性要求较高的控制，请避免在 UI 线程中直接进行阻塞调用（例如长时间的 CommandCalibrate），应在后台任务中调用。

文件位置
- 源码：pro/ApiLayer.cs
- 说明：本文件 pro/ApiLayer.md

字段说明（JSON 字段 -> 中文名与说明）

以下为 ApiLayer.GetStatusJson 返回的 JSON 各字段说明，类型、单位与更新时间说明：

- AxialUpper
  - 中文名：轴向上限
  - 类型：double（数值），单位：毫米（mm）
  - 含义：轴向判断的上限阈值。由 SetAxialLimits 设置，SingleStep 使用此值判断轴向是否通过。

- AxialLower
  - 中文名：轴向下限
  - 类型：double，单位：毫米（mm）
  - 含义：轴向判断的下限阈值。由 SetAxialLimits 设置。

- NormalUpper
  - 中文名：法向上限
  - 类型：double，单位：毫米（mm）
  - 含义：法向判断的上限阈值。由 SetNormalLimits 设置。

- NormalLower
  - 中文名：法向下限
  - 类型：double，单位：毫米（mm）
  - 含义：法向判断的下限阈值。由 SetNormalLimits 设置。

- PollingIntervalMs
  - 中文名：轮询间隔（毫秒）
  - 类型：int，单位：毫秒（ms）
  - 含义：DigitalIOManager 轮询 DI 模块的时间间隔。由 SetPollingInterval 设置。

- Y2DelayMs
  - 中文名：Y2 置位延时（毫秒）
  - 类型：int，单位：毫秒（ms）
  - 含义：当 run 返回 false 时，Y2（DO2）保持置位的持续时间。由 SetY2Delay 设置。

- AxialOffset
  - 中文名：轴向偏移量（原始值）
  - 类型：int（传感器原始寄存器值）
  - 含义：校准时记录的轴向原始读数，作为位移计算的基准。由 CommandCalibrate 更新。

- NormalOffset
  - 中文名：法向偏移量（原始值）
  - 类型：int
  - 含义：校准时记录的法向原始读数，作为位移计算的基准。由 CommandCalibrate 更新。

- AxialRaw
  - 中文名：轴向原始值（寄存器）
  - 类型：int
  - 含义：最近一次读取到的轴向传感器原始寄存器值（未经转换）。由 CommandRun/CommandCalibrate/轮询更新。

- AxialMm
  - 中文名：轴向位移（毫米）
  - 类型：double，单位：mm
  - 含义：AxialRaw 经分辨率（RESOLUTION_AXIAL）换算后的物理位移值：AxialMm = AxialRaw * RESOLUTION_AXIAL。

- AxialDisplacement
  - 中文名：轴向位移（相对偏移，mm）
  - 类型：double，单位：mm
  - 含义：相对于 AxialOffset 的位移差（用于判断是否在阈值范围内）。由 LogicJudgment 计算并在 SingleStep/Calibrate 后更新。

- AxialConclusion
  - 中文名：轴向判断结果（布尔）
  - 类型：bool
  - 含义：轴向是否通过判断（true = PASS，false = FAIL）。由 LogicJudgment 基于阈值和位移计算得出。

- NormalRaw
  - 中文名：法向原始值（寄存器）
  - 类型：int
  - 含义：最近一次读取到的法向传感器原始寄存器值。由 CommandRun/CommandCalibrate/轮询更新。

- NormalMm
  - 中文名：法向位移（毫米）
  - 类型：double，单位：mm
  - 含义：NormalRaw 经 RESOLUTION_NORMAL 换算得到的物理位移值。

- NormalDisplacement
  - 中文名：法向位移（相对偏移，mm）
  - 类型：double，单位：mm
  - 含义：相对于 NormalOffset 的位移差。由 LogicJudgment 计算并在 SingleStep/Calibrate 后更新。

- NormalConclusion
  - 中文名：法向判断结果（布尔）
  - 类型：bool
  - 含义：法向是否通过判断（true = PASS，false = FAIL）。

- OverallResult
  - 中文名：最终综合结果（布尔）
  - 类型：bool
  - 含义：轴向与法向同时通过时为 true（AxialConclusion && NormalConclusion），表示 SingleStep 的总体通过/失败。

- PollingRunning
  - 中文名：轮询运行状态（布尔）
  - 类型：bool
  - 含义：DigitalIOManager 的轮询线程是否处于运行状态（true=运行中）。由 CommandStart/CommandStop 控制。

示例 JSON 解释（示例）
```
{"AxialUpper":10,"AxialLower":-10,"NormalUpper":5,"NormalLower":-5,"PollingIntervalMs":50,"Y2DelayMs":1000,"AxialOffset":0,"NormalOffset":0,"AxialRaw":0,"AxialMm":0,"AxialDisplacement":0,"AxialConclusion":false,"NormalRaw":0,"NormalMm":0,"NormalDisplacement":0,"NormalConclusion":false,"OverallResult":false,"PollingRunning":false}
```

解释示例：
- 当前轴向上下限为 [-10, 10] mm，法向上下限为 [-5, 5] mm；
- 轮询间隔为 50 ms，Y2 置位时长为 1000 ms；
- 当前尚未校准（偏移量为 0），最近一次读取到的原始值为 0（轴向与法向），换算为物理量后位移均为 0；
- 两路传感器判断均为 false（不通过），最终综合结果为 false；
- 轮询线程当前未在运行（PollingRunning=false）。

如果你同意，我会把这部分追加到 ApiLayer.md 的末尾（已追加）。


