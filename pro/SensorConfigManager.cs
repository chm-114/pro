namespace pro;

/// <summary>
/// 传感器配置管理器
/// 用于管理所有传感器的配置，支持未来扩展
/// 当添加第三个或更多从站时，只需在此处添加配置即可
/// </summary>
public class SensorConfigManager
{
    /// <summary>轴向传感器（LR400，Slave 10）</summary>
    public static readonly ModbusConfig ConfigAxial = new()
    {
        SlaveId = 10,
        PortName = "COM7",
        BaudRate = 38400,
        ReadTimeout = 500,
        WriteTimeout = 500,
        StartAddress = 0x0000,
        DataType = 1  // int32
    };

    /// <summary>法向传感器（WTX-J200，Slave 9）</summary>
    public static readonly ModbusConfig ConfigNormal = new()
    {
        SlaveId = 9,
        PortName = "COM7",
        BaudRate = 38400,
        ReadTimeout = 500,
        WriteTimeout = 500,
        StartAddress = 0x0064,
        DataType = 0  // int16
    };

    // 未来扩展：第三个传感器的配置模板
    // public static readonly ModbusConfig ConfigThird = new()
    // {
    //     SlaveId = XX,
    //     PortName = "COM7",
    //     BaudRate = 38400,
    //     ReadTimeout = 500,
    //     WriteTimeout = 500,
    //     StartAddress = 0x0032,
    //     DataType = X  // 0=int16, 1=int32
    // };
}
