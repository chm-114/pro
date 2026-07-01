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


