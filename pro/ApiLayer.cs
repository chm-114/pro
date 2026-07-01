using System.Text.Json;

namespace pro;

/// <summary>
/// 简单本地 API 层，封装核心控制与状态读取方法，供 GUI 调用。
/// 通过方法调用实现：设置/读取参数、触发命令、查询状态。
/// </summary>
public static class ApiLayer
{
    private static SensorApplication? _app;
    private static DigitalIOManager? _ioManager;

    public static void Initialize(SensorApplication app, DigitalIOManager ioManager)
    {
        _app = app;
        _ioManager = ioManager;
    }

    // ========== 设置类 ==========
    public static void SetAxialLimits(double lower, double upper)
    {
        if (_app == null) throw new InvalidOperationException("ApiLayer not initialized");
        _app.LowerLimitAxial = lower;
        _app.UpperLimitAxial = upper;
    }

    public static void SetNormalLimits(double lower, double upper)
    {
        if (_app == null) throw new InvalidOperationException("ApiLayer not initialized");
        _app.LowerLimitNormal = lower;
        _app.UpperLimitNormal = upper;
    }

    public static void SetPollingInterval(int ms)
    {
        if (_ioManager == null) throw new InvalidOperationException("ApiLayer not initialized");
        _ioManager.PollingIntervalMs = ms;
    }

    public static void SetY2Delay(int ms)
    {
        if (_ioManager == null) throw new InvalidOperationException("ApiLayer not initialized");
        _ioManager.DO2_DURATION_MS = ms;
        // keep DO1 same as DO2 by default
        _ioManager.DO1_DURATION_MS = ms;
    }

    // ========== 触发命令 ==========
    public static void CommandStart()
    {
        if (_ioManager == null) throw new InvalidOperationException("ApiLayer not initialized");
        _ioManager.Start();
    }

    public static void CommandStop()
    {
        if (_ioManager == null) throw new InvalidOperationException("ApiLayer not initialized");
        _ioManager.Stop();
    }

    public static (bool Axial, bool Normal) CommandRun()
    {
        if (_app == null) throw new InvalidOperationException("ApiLayer not initialized");
        return _app.SingleStep();
    }

    public static void CommandCalibrate()
    {
        if (_app == null) throw new InvalidOperationException("ApiLayer not initialized");
        _app.Calibrate();
    }

    // ========== 读取状态 ==========
    public static object GetStatus()
    {
        if (_app == null || _ioManager == null) throw new InvalidOperationException("ApiLayer not initialized");

        var status = new
        {
            // 可写参数
            AxialUpper = _app.UpperLimitAxial,
            AxialLower = _app.LowerLimitAxial,
            NormalUpper = _app.UpperLimitNormal,
            NormalLower = _app.LowerLimitNormal,
            PollingIntervalMs = _ioManager.PollingIntervalMs,
            Y2DelayMs = _ioManager.DO2_DURATION_MS,

            // 只读状态
            AxialOffset = _app.OffsetAxial,
            NormalOffset = _app.OffsetNormal,
            AxialRaw = _app.LastAxialRaw,
            AxialMm = _app.LastAxialMm,
            AxialDisplacement = _app.LastAxialDisplacement,
            AxialConclusion = _app.LastAxialConclusion,
            NormalRaw = _app.LastNormalRaw,
            NormalMm = _app.LastNormalMm,
            NormalDisplacement = _app.LastNormalDisplacement,
            NormalConclusion = _app.LastNormalConclusion,
            OverallResult = _app.LastOverallResult,

            PollingRunning = _ioManager.IsRunning,
        };

        return status;
    }

    public static string GetStatusJson()
    {
        var status = GetStatus();
        return JsonSerializer.Serialize(status);
    }
}
