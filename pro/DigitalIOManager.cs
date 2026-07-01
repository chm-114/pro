using System.Diagnostics;

namespace pro;

/// <summary>
/// 4DI/4DO 数字量模块管理器
/// 
/// 核心职责:
/// 1. 后台线程轮询 DI1 状态
/// 2. 跟踪 DI1 的持续置位时间
/// 3. 当 DI1 持续置位达到 t1 (0.5秒) 时，触发 run 指令
/// 4. 根据 run 返回值，控制 DO1 的输出
/// 5. 支持启动/停止轮询线程
/// 
/// 时间参数（可在代码中调整）:
/// - 轮询间隔: 50ms
/// - DI1 持续置位时间 (t1): 500ms (0.5秒)
/// - DO1 输出持续时间: 1000ms (1秒)
/// </summary>
public class DigitalIOManager
{
    // ========== 可配置时间参数 ==========
    /// <summary>轮询间隔 (毫秒) - 可在此自由调整</summary>
    public int PollingIntervalMs { get; set; } = 50;

    /// <summary>DI1 持续置位时间阈值 (毫秒)</summary>
    public int DI1_THRESHOLD_MS { get; set; } = 500;  // 0.5 秒

    /// <summary>DO1 输出持续时间 (毫秒)</summary>
    public int DO1_DURATION_MS { get; set; } = 1000;  // 1 秒
    /// <summary>DO2 输出持续时间 (毫秒)，用于 Y2 置位延迟配置</summary>
    public int DO2_DURATION_MS { get; set; } = 1000;  // 1 秒

    // ========== 内部状态 ==========
    private readonly DigitalIOModule _ioModule;
    private readonly SensorApplication _sensorApp;
    private Thread? _pollingThread;
    private CancellationTokenSource? _cancellationTokenSource;
    private readonly object _stateLock = new();

    // DI1 状态跟踪
    private bool _di1PreviousState = false;
    private DateTime _di1OnsetTime = DateTime.MinValue;
    private double _di1ContinuousDuration = 0.0;  // 当前 DI1 持续时间 (秒)
    private DateTime _lastSuccessfulReadTime = DateTime.MinValue;
    private int _readErrorCount = 0;
    private readonly Stopwatch _stopwatch = Stopwatch.StartNew();
    private double _di1OnsetElapsed = -1.0; // 单调时钟上的首次置位时间（秒）
    private double _di1AccumulatedMs = 0.0; // 累计的高电平时间（毫秒），基于轮询间隔累加
    private bool _di1RunTriggered = false; // 已触发 run 标志，需等复位后才能再次触发

    // DO1 控制状态
    private bool _do1_OutputActive = false;
    private bool _do2_OutputActive = false;

    // 轮询运行状态
    private bool _isRunning = false;

    public DigitalIOManager(SensorApplication sensorApp)
    {
        _sensorApp = sensorApp ?? throw new ArgumentNullException(nameof(sensorApp));
        _ioModule = new DigitalIOModule();
    }

    public DigitalIOManager(SensorApplication sensorApp, DigitalIOConfig config)
    {
        _sensorApp = sensorApp ?? throw new ArgumentNullException(nameof(sensorApp));
        _ioModule = new DigitalIOModule(config);
    }

    /// <summary>
    /// 启动轮询线程
    /// </summary>
    public void Start()
    {
        lock (_stateLock)
        {
            if (_isRunning)
            {
                Console.WriteLine("轮询已在运行");
                return;
            }

            _isRunning = true;
            _cancellationTokenSource = new CancellationTokenSource();

            _pollingThread = new Thread(() => PollingLoop(_cancellationTokenSource.Token))
            {
                Name = "DigitalIO_Polling_Thread",
                IsBackground = true
            };

            _pollingThread.Start();
            Console.WriteLine("✓ DI/DO 轮询已启动");
        }
    }

    /// <summary>
    /// 当 run 返回 false 时，由外部调用触发 Y1/Y2 指示脉冲（异步，不阻塞调用者）
    /// </summary>
    public void TriggerFailOutputs()
    {
        // 在一个独立任务内执行 DO 控制，避免阻塞调用线程
        _ = Task.Run(async () =>
        {
            try
            {
                lock (_stateLock)
                {
                    _ioModule.ControlDO(0, true);
                    _ioModule.ControlDO(1, true);
                    _do1_OutputActive = true;
                    _do2_OutputActive = true;
                }

                await Task.Delay(DO1_DURATION_MS);

                lock (_stateLock)
                {
                    _ioModule.ControlDO(0, false);
                    _ioModule.ControlDO(1, false);
                    _do1_OutputActive = false;
                    _do2_OutputActive = false;
                }
            }
            catch { /* 忽略错误 */ }
        });
    }

    /// <summary>
    /// 停止轮询线程
    /// </summary>
    public void Stop()
    {
        lock (_stateLock)
        {
            if (!_isRunning)
            {
                Console.WriteLine("轮询未在运行");
                return;
            }

            _isRunning = false;
            _cancellationTokenSource?.Cancel();

            // 等待线程结束
            if (_pollingThread != null && _pollingThread.IsAlive)
            {
                _pollingThread.Join(2000);
            }

            // 确保 DO1 关闭
            try
            {
                _ioModule.ControlDO(0, false);
                _do1_OutputActive = false;
            }
            catch { /* 忽略错误 */ }

            Console.WriteLine("✓ DI/DO 轮询已停止");
        }
    }

    /// <summary>
    /// 获取当前 DI1 持续置位时间 (秒)
    /// 用于监控和调试
    /// </summary>
    public double GetDI1ContinuousDuration()
    {
        lock (_stateLock)
        {
            return _di1ContinuousDuration;
        }
    }

    /// <summary>
    /// 返回调试信息，包含当前轮询状态、原始 DI 寄存器、DI1 状态、持续时长等
    /// </summary>
    public string GetDebugInfo()
    {
        // 读取原始 DI 寄存器不要在持有 _stateLock 时进行，以免阻塞轮询线程
        ushort raw = 0;
        bool readOk = true;
        try
        {
            raw = _ioModule.ReadDI();
        }
        catch (Exception ex)
        {
            readOk = false;
        }

        // 之后再抓取状态快照
        lock (_stateLock)
        {
            bool di1 = (raw & DigitalIOConfig.DI_X1_MASK) != 0;
            string rawStr = readOk ? $"0x{raw:X4}" : "<read-failed>";

            return $"Running: {_isRunning}\n" +
                   $"RawDI: {rawStr}\n" +
                   $"DI1: {di1}\n" +
                   $"DI1ContinuousDuration: {_di1ContinuousDuration:F3}s\n" +
                   $"DI1AccumulatedMs: {_di1AccumulatedMs:F0}ms\n" +
                   $"DI1RunTriggered: {_di1RunTriggered}\n" +
                   $"DI1OnsetTime: {_di1OnsetTime:O}\n" +
                   $"LastSuccessfulRead: {_lastSuccessfulReadTime:O}\n" +
                   $"ReadErrorCount: {_readErrorCount}\n" +
                   $"ThresholdMs: {DI1_THRESHOLD_MS}\n" +
                   $"PollingIntervalMs: {PollingIntervalMs}\n" +
                   $"DO1_OutputActive: {_do1_OutputActive}";
        }
    }

    /// <summary>
    /// 直接返回原始 DI 寄存器值（未经掩码）以便扫描 bit 位
    /// </summary>
    public ushort GetRawDIValue()
    {
        // 不在 _stateLock 内调用 ReadDI，避免阻塞轮询线程
        try
        {
            return _ioModule.ReadDI();
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>
    /// 获取轮询运行状态
    /// </summary>
    public bool IsRunning
    {
        get
        {
            lock (_stateLock)
            {
                return _isRunning;
            }
        }
    }

    // ========== 私有方法：轮询循环 ==========

    private void PollingLoop(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                string? runMessage = null;
                lock (_stateLock)
                {
                    // 1. 读取 DI1 状态 (位 0)
                    bool di1Current;
                    try
                    {
                        di1Current = _ioModule.ReadDIChannel(0);
                        _lastSuccessfulReadTime = DateTime.Now;
                    }
                    catch
                    {
                        // 记录失败次数并继续（不抛出）
                        _readErrorCount++;
                        continue;
                    }

                    // 2. 更新 DI1 持续时间：使用轮询间隔累加耗时作为累加条件
                    if (di1Current)
                    {
                        // 首次检测到高电平，记录 onset 时间用于 debug
                        if (_di1OnsetTime == DateTime.MinValue)
                        {
                            _di1OnsetTime = DateTime.Now;
                            _di1OnsetElapsed = _stopwatch.Elapsed.TotalSeconds;
                            _di1AccumulatedMs = 0.0;
                        }

                        // 按轮询间隔累加（以毫秒计）
                        _di1AccumulatedMs += PollingIntervalMs;
                        _di1ContinuousDuration = _di1AccumulatedMs / 1000.0;

                        // 如果尚未触发且累计时间达到阈值，则触发 run
                        if (!_di1RunTriggered && _di1AccumulatedMs >= DI1_THRESHOLD_MS)
                        {
                            // 触发条件满足，调用 run 指令（在锁内执行通讯，结果准备在锁外打印）
                            try
                            {
                                var (axialResult, normalResult) = _sensorApp.SingleStep();
                                bool runResult = axialResult && normalResult;

                                // 根据 run 结果，控制 DO1（在另一个任务中执行）
                                if (!runResult)
                                {
                                    _ = Task.Run(async () =>
                                    {
                                        try
                                        {
                                            // 同时置位 Y1 和 Y2
                                            _ioModule.ControlDO(0, true);
                                            _ioModule.ControlDO(1, true);
                                            _do1_OutputActive = true;
                                            _do2_OutputActive = true;
                                            await Task.Delay(DO1_DURATION_MS);
                                            _ioModule.ControlDO(0, false);
                                            _ioModule.ControlDO(1, false);
                                            _do1_OutputActive = false;
                                            _do2_OutputActive = false;
                                        }
                                        catch { /* 忽略错误 */ }
                                    });
                                }

                                // 标记已触发，直到输入复位才可再次触发
                                _di1RunTriggered = true;

                                // 准备打印简洁结果信息到控制台（在释放锁后执行）
                                runMessage = $"? run triggered: {(runResult ? "PASS" : "FAIL")}";
                            }
                            catch (Exception ex)
                            {
                                // 触发 run 时发生异常，记录但不终止轮询
                                _readErrorCount++;
                                runMessage = $"? run triggered: EXCEPTION: {ex.Message}";
                            }
                        }
                    }
                    else
                    {
                        // 当前为低电平：重置计时器与触发标志
                        _di1AccumulatedMs = 0.0;
                        _di1ContinuousDuration = 0.0;
                        _di1OnsetTime = DateTime.MinValue;
                        _di1OnsetElapsed = -1.0;
                        _di1RunTriggered = false;
                    }

                    // 多余的基于 DI1ContinuousDuration 的触发逻辑已移除，使用基于轮询累加的触发机制
                }

                // 5. 按指定间隔睡眠
                // 在释放锁后打印 run 结果信息（如果有），以免在锁内阻塞控制台输出
                if (!string.IsNullOrEmpty(runMessage))
                {
                    try { Console.WriteLine(runMessage); } catch { }
                }

                Thread.Sleep(PollingIntervalMs);
            }
            catch { /* 忽略错误，继续轮询 */ }
        }
    }
}
