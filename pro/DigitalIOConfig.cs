namespace pro;

/// <summary>
/// 4DI/4DO 数字量模块的 Modbus 配置
/// 中盛科技 Modbus RTU 开发规范
/// </summary>
public class DigitalIOConfig : ModbusConfig
{
    /// <summary>
    /// DI 汇总寄存器地址 (读取 DI1-DI4 状态)
    /// </summary>
    public const ushort DI_SUMMARY_ADDRESS = 0x0032;

    /// <summary>
    /// DO 控制地址映射
    /// Y1 (DO1) -> 0x0000
    /// Y2 (DO2) -> 0x0001
    /// Y3 (DO3) -> 0x0002
    /// Y4 (DO4) -> 0x0003
    /// </summary>
    public const ushort DO_Y1_ADDRESS = 0x0000;
    public const ushort DO_Y2_ADDRESS = 0x0001;
    public const ushort DO_Y3_ADDRESS = 0x0002;
    public const ushort DO_Y4_ADDRESS = 0x0003;

    /// <summary>
    /// DO 控制值
    /// ON:  0xFF00
    /// OFF: 0x0000
    /// </summary>
    public const ushort DO_ON = 0xFF00;
    public const ushort DO_OFF = 0x0000;

    /// <summary>
    /// DI 位掩码
    /// Bit 0 -> DI1/X1
    /// Bit 1 -> DI2/X2
    /// Bit 2 -> DI3/X3
    /// Bit 3 -> DI4/X4
    /// </summary>
    public const ushort DI_X1_MASK = 0x0001;  // Bit 0
    public const ushort DI_X2_MASK = 0x0002;  // Bit 1
    public const ushort DI_X3_MASK = 0x0004;  // Bit 2
    public const ushort DI_X4_MASK = 0x0008;  // Bit 3

    /// <summary>
    /// 默认配置工厂方法
    /// 创建符合中盛科技规范的配置
    /// </summary>
    public static DigitalIOConfig CreateDefault()
    {
        var config = new DigitalIOConfig
        {
            SlaveId = 1,
            PortName = "COM7",
            BaudRate = 38400,          // 与传感器(LR400/WTX-J200)保持一致，共享同一个串口
            ReadTimeout = 500,
            WriteTimeout = 500,
            StartAddress = DI_SUMMARY_ADDRESS,
            DataType = 0  // int16 (16位寄存器，对应 DI1-DI4)
        };

        return config;
    }

    public override string ToString()
    {
        return $"4DI/4DO Module Slave[{SlaveId:D2}] {PortName} @ {BaudRate}bps";
    }
}
