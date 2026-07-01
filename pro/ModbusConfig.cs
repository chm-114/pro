namespace pro;

/// <summary>
/// Modbus 通讯配置
/// 用于定义一个从站的所有通讯参数
/// 支持在同一端口上配置多个不同的从站
/// </summary>
public class ModbusConfig
{
    /// <summary>从站地址（Slave ID）</summary>
    public byte SlaveId { get; set; }

    /// <summary>串口名称</summary>
    public string PortName { get; set; } = "COM7";

    /// <summary>波特率</summary>
    public int BaudRate { get; set; } = 38400;

    /// <summary>读取超时 (ms)</summary>
    public int ReadTimeout { get; set; } = 500;

    /// <summary>写入超时 (ms)</summary>
    public int WriteTimeout { get; set; } = 500;

    /// <summary>寄存器起始地址</summary>
    public ushort StartAddress { get; set; } = 0x0000;

    /// <summary>数据类型（0=int16, 1=int32）</summary>
    public int DataType { get; set; } = 1;  // 默认int32

    public override string ToString()
    {
        return $"Slave[{SlaveId:D2}] {PortName} @ {BaudRate}bps";
    }
}

