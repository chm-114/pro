namespace pro;

/// <summary>
/// 传感器应用层
/// 包含单步运行、校准等业务逻辑
/// 支持多个从站（LR400、WTX-J200及未来的第三个传感器）
/// </summary>
public class SensorApplication
{
    // 轴向传感器（LR400，Slave 10）
    private readonly ModbusConfig _configAxial;
    private int _offsetAxial = 0;      // 使用原始值作为偏移量
    private double _upperLimitAxial = 10.0;
    private double _lowerLimitAxial = -10.0;
    private const double RESOLUTION_AXIAL = 0.1;  // LR400: 0.1 mm/bit

    // 可供 GUI 调整和读取的状态/结果
    public double UpperLimitAxial { get => _upperLimitAxial; set => _upperLimitAxial = value; }
    public double LowerLimitAxial { get => _lowerLimitAxial; set => _lowerLimitAxial = value; }
    public int OffsetAxial { get => _offsetAxial; set => _offsetAxial = value; }

    public int LastAxialRaw { get; private set; }
    public double LastAxialMm { get; private set; }
    public double LastAxialDisplacement { get; private set; }
    public bool LastAxialConclusion { get; private set; }

    // 法向传感器（WTX-J200，Slave 9）
    private readonly ModbusConfig _configNormal;
    private int _offsetNormal = 0;     // 使用原始值作为偏移量
    private double _upperLimitNormal = 5.0;
    private double _lowerLimitNormal = -5.0;
    private const double RESOLUTION_NORMAL = 0.01;  // WTX-J200: 0.01 mm/bit

    public double UpperLimitNormal { get => _upperLimitNormal; set => _upperLimitNormal = value; }
    public double LowerLimitNormal { get => _lowerLimitNormal; set => _lowerLimitNormal = value; }
    public int OffsetNormal { get => _offsetNormal; set => _offsetNormal = value; }

    public int LastNormalRaw { get; private set; }
    public double LastNormalMm { get; private set; }
    public double LastNormalDisplacement { get; private set; }
    public bool LastNormalConclusion { get; private set; }

    public bool LastOverallResult { get; private set; }

    // 防止并发冲突：轮询线程 vs 主线程的并发访问
    private readonly object _sensorLock = new();

    public SensorApplication()
    {
        // 使用配置管理器获取配置
        _configAxial = SensorConfigManager.ConfigAxial;
        _configNormal = SensorConfigManager.ConfigNormal;
    }

    /// <summary>
    /// 单步运行方法
    /// 1. 读取LR400的数值，保存为轴向传感器值
    /// 2. 读取WTX-200的数值，保存为法向传感器值
    /// 3. 调用逻辑判断方法进行轴向判断（run指令）
    /// 4. 调用逻辑判断方法进行法向判断（run指令）
    /// 5. 返回两个结论
    /// </summary>
    public (bool AxialConclusion, bool NormalConclusion) SingleStep()
    {
        lock (_sensorLock)
        {
            try
            {
                // 读取轴向传感器（LR400）
                int axialRaw = ModbusEngine.ExecuteModbus(_configAxial, 0x04);
                double axialMm = axialRaw * RESOLUTION_AXIAL;
                // 记录供 GUI 读取
                LastAxialRaw = axialRaw;
                LastAxialMm = axialMm;

                // 读取法向传感器（WTX-J200）
                int normalRaw = ModbusEngine.ExecuteModbus(_configNormal, 0x04);
                double normalMm = normalRaw * RESOLUTION_NORMAL;
                // 记录供 GUI 读取
                LastNormalRaw = normalRaw;
                LastNormalMm = normalMm;

                // 逻辑判断
                var resultAxial = LogicJudgment.Execute(
                    _upperLimitAxial, _lowerLimitAxial, _offsetAxial, axialRaw, "run", RESOLUTION_AXIAL);
                var resultNormal = LogicJudgment.Execute(
                    _upperLimitNormal, _lowerLimitNormal, _offsetNormal, normalRaw, "run", RESOLUTION_NORMAL);
                // 记录判断结果和位移
                LastAxialDisplacement = resultAxial.Displacement;
                LastNormalDisplacement = resultNormal.Displacement;
                LastAxialConclusion = resultAxial.Conclusion;
                LastNormalConclusion = resultNormal.Conclusion;
                LastOverallResult = resultAxial.Conclusion && resultNormal.Conclusion;

                // 返回两个结论
                return (resultAxial.Conclusion, resultNormal.Conclusion);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ 单步运行失败: {ex.Message}");
                throw;
            }
        }
    }

    /// <summary>
    /// 校准方法
    /// 1. 读取LR400的数值作为轴向实际值
    /// 2. 读取WTX-200的数值作为法向实际值
    /// 3. 调用逻辑判断方法两次（j指令），将返回的位移作为新偏移量
    /// 4. 校准后，若再次运行逻辑判断，返回的位移应该是0
    /// </summary>
    public void Calibrate()
    {
        lock (_sensorLock)
        {
            try
            {
                // 步骤1：读取轴向传感器并校准
                int axialRaw = ModbusEngine.ExecuteModbus(_configAxial, 0x04);
                var resultAxial = LogicJudgment.Execute(
                    _upperLimitAxial, _lowerLimitAxial, _offsetAxial, axialRaw, "j", RESOLUTION_AXIAL);

                // 将轴向偏移量设置成新的原始值
                _offsetAxial = axialRaw;
                // 记录
                LastAxialRaw = axialRaw;
                LastAxialMm = axialRaw * RESOLUTION_AXIAL;
                LastAxialDisplacement = resultAxial.Displacement;
                LastAxialConclusion = resultAxial.Conclusion;

                // 步骤2：读取法向传感器并校准
                int normalRaw = ModbusEngine.ExecuteModbus(_configNormal, 0x04);
                var resultNormal = LogicJudgment.Execute(
                    _upperLimitNormal, _lowerLimitNormal, _offsetNormal, normalRaw, "j", RESOLUTION_NORMAL);

                // 将法向偏移量设置成新的原始值
                _offsetNormal = normalRaw;
                // 记录
                LastNormalRaw = normalRaw;
                LastNormalMm = normalRaw * RESOLUTION_NORMAL;
                LastNormalDisplacement = resultNormal.Displacement;
                LastNormalConclusion = resultNormal.Conclusion;

                LastOverallResult = LastAxialConclusion && LastNormalConclusion;

                Console.WriteLine("✓ 校准完成！下次运行时，位移值应为0");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ 校准失败: {ex.Message}");
                throw;
            }
        }
    }
}
