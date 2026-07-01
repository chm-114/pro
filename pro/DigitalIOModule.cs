using System.Buffers.Binary;

namespace pro;

/// <summary>
/// 4DI/4DO 数字量模块的控制类
/// 支持 DI 读取和 DO 控制
/// 线程安全设计，支持并发访问
/// </summary>
public class DigitalIOModule
{
    private readonly DigitalIOConfig _config;
    private readonly object _lock = new();

    public DigitalIOModule()
    {
        _config = DigitalIOConfig.CreateDefault();
    }

    public DigitalIOModule(DigitalIOConfig config)
    {
        _config = config;
    }

    /// <summary>
    /// 读取 DI 状态
    /// 返回原始的 16 位数值，各位对应 DI1-DI4
    /// </summary>
    /// <returns>
    /// Bit 0: DI1/X1
    /// Bit 1: DI2/X2
    /// Bit 2: DI3/X3
    /// Bit 3: DI4/X4
    /// </returns>
    public ushort ReadDI()
    {
        lock (_lock)
        {
            try
            {
                // 使用功能码 0x04: 读输入寄存器
                var config = new ModbusConfig
                {
                    SlaveId = _config.SlaveId,
                    PortName = _config.PortName,
                    BaudRate = _config.BaudRate,
                    ReadTimeout = _config.ReadTimeout,
                    WriteTimeout = _config.WriteTimeout,
                    StartAddress = DigitalIOConfig.DI_SUMMARY_ADDRESS,
                    DataType = 0  // int16
                };

                int rawValue = ModbusEngine.ExecuteModbus(config, 0x04);
                return (ushort)rawValue;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠ DI 读取失败: {ex.Message}");
                throw;
            }
        }
    }

    /// <summary>
    /// 控制单个 DO 输出
    /// </summary>
    /// <param name="doIndex">DO 通道 (0=Y1, 1=Y2, 2=Y3, 3=Y4)</param>
    /// <param name="isOn">true=打开输出, false=关闭输出</param>
    public void ControlDO(int doIndex, bool isOn)
    {
        if (doIndex < 0 || doIndex > 3)
            throw new ArgumentOutOfRangeException(nameof(doIndex), "DO 通道必须在 0-3 之间");

        lock (_lock)
        {
            try
            {
                ushort[] doAddresses = new[]
                {
                    DigitalIOConfig.DO_Y1_ADDRESS,
                    DigitalIOConfig.DO_Y2_ADDRESS,
                    DigitalIOConfig.DO_Y3_ADDRESS,
                    DigitalIOConfig.DO_Y4_ADDRESS
                };

                ushort address = doAddresses[doIndex];
                int writeValue = isOn ? DigitalIOConfig.DO_ON : DigitalIOConfig.DO_OFF;

                var config = new ModbusConfig
                {
                    SlaveId = _config.SlaveId,
                    PortName = _config.PortName,
                    BaudRate = _config.BaudRate,
                    ReadTimeout = _config.ReadTimeout,
                    WriteTimeout = _config.WriteTimeout,
                    StartAddress = address,
                    DataType = 0
                };

                // 功能码 0x05: 写单线圈
                ModbusEngine.ExecuteModbus(config, 0x05, writeValue);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠ DO 控制失败 (Y{doIndex + 1}): {ex.Message}");
                throw;
            }
        }
    }

    /// <summary>
    /// 读取特定 DI 通道的状态
    /// </summary>
    /// <param name="diIndex">DI 通道 (0=X1, 1=X2, 2=X3, 3=X4)</param>
    /// <returns>true=置位, false=未置位</returns>
    public bool ReadDIChannel(int diIndex)
    {
        if (diIndex < 0 || diIndex > 3)
            throw new ArgumentOutOfRangeException(nameof(diIndex), "DI 通道必须在 0-3 之间");

        ushort[] masks = new[]
        {
            DigitalIOConfig.DI_X1_MASK,
            DigitalIOConfig.DI_X2_MASK,
            DigitalIOConfig.DI_X3_MASK,
            DigitalIOConfig.DI_X4_MASK
        };

        ushort diValue = ReadDI();
        return (diValue & masks[diIndex]) != 0;
    }

    /// <summary>
    /// 启用 DO 输出并设置自动关闭延时
    /// </summary>
    /// <param name="doIndex">DO 通道 (0=Y1, 1=Y2, 2=Y3, 3=Y4)</param>
    /// <param name="durationMs">输出保持时间 (毫秒)</param>
    public async Task ControlDOWithTimeout(int doIndex, int durationMs)
    {
        ControlDO(doIndex, true);
        await Task.Delay(durationMs);
        ControlDO(doIndex, false);
    }
}
