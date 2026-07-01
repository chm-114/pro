using System.IO.Ports;

namespace pro;

/// <summary>
/// Modbus 通讯引擎
/// 支持任意从站，提供统一的读写接口
/// 支持在同一端口上管理多个从站
/// </summary>
public class ModbusEngine
{
    private static readonly object _portLock = new();
    private static readonly Dictionary<string, SerialPort> _ports = new();

    /// <summary>
    /// 执行 Modbus 通讯（读取或写入）
    /// </summary>
    /// <param name="config">Modbus 配置（包含从站地址、波特率等）</param>
    /// <param name="functionCode">功能码（0x03=读保持寄存器, 0x04=读输入寄存器, 0x06=写单寄存器）</param>
    /// <param name="writeValue">写入值（读取时忽略此参数）</param>
    /// <returns>读取的值（写入时返回写入的值）</returns>
    public static int ExecuteModbus(ModbusConfig config, byte functionCode, int writeValue = 0)
    {
        lock (_portLock)
        {
            // 获取或创建该端口的 SerialPort 实例
            SerialPort port = GetOrCreatePort(config);

            try
            {
                byte[] request = BuildModbusRequest(config, functionCode, writeValue);

                // 清空接收缓冲
                port.DiscardInBuffer();

                // 发送请求
                port.Write(request, 0, request.Length);
                System.Threading.Thread.Sleep(50);

                // 确定响应长度
                int responseLength;
                if (functionCode == 0x05 || functionCode == 0x06)
                {
                    responseLength = 8;
                }
                else
                {
                    responseLength = config.DataType == 0 ? 7 : 9;
                }

                // 接收响应
                byte[] response = new byte[responseLength];
                int bytesRead = port.Read(response, 0, responseLength);

                if (bytesRead != responseLength)
                {
                    throw new InvalidOperationException($"响应长度不符 (期望{responseLength}, 收到{bytesRead})");
                }

                // 验证 CRC
                if (!ModbusUtil.VerifyResponse(response, bytesRead))
                {
                    throw new InvalidOperationException("CRC 校验失败");
                }

                // 提取数据
                int value = ExtractValue(response, functionCode, config.DataType);
                return value;
            }
            catch (TimeoutException ex)
            {
                Console.WriteLine($"✗ {config} 通讯超时");
                throw new InvalidOperationException($"Modbus 通讯超时", ex);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ {config} 通讯失败: {ex.Message}");
                throw;
            }
        }
    }

    /// <summary>
    /// 获取或创建串口连接
    /// </summary>
    private static SerialPort GetOrCreatePort(ModbusConfig config)
    {
        string key = config.PortName;

        if (!_ports.ContainsKey(key))
        {
            Console.WriteLine($"[初始化] 打开串口: {config.PortName} @ {config.BaudRate} bps");
            SerialPort port = new(config.PortName, config.BaudRate, Parity.None, 8, StopBits.One)
            {
                ReadTimeout = config.ReadTimeout,
                WriteTimeout = config.WriteTimeout
            };
            port.Open();
            _ports[key] = port;
            Console.WriteLine($"[初始化] ✓ 串口已打开\n");
        }

        return _ports[key];
    }

    /// <summary>
    /// 构建 Modbus 请求帧
    /// 根据配置自动确定寄存器地址和数量
    /// </summary>
    private static byte[] BuildModbusRequest(ModbusConfig config, byte functionCode, int writeValue)
    {
        // 使用配置中的起始地址（高级用法）
        ushort startAddress = config.StartAddress;

        if (functionCode == 0x05)  // 写单线圈 (Write Single Coil)
        {
            // 功能码 0x05 格式: SlaveId(1) + FunctionCode(1) + Address(2) + Value(2) + CRC(2)
            // Value 为 0xFF00 (ON) 或 0x0000 (OFF)
            byte[] request = new byte[8];
            request[0] = config.SlaveId;
            request[1] = functionCode;
            request[2] = (byte)(startAddress >> 8);      // 地址高字节
            request[3] = (byte)(startAddress & 0xFF);    // 地址低字节
            request[4] = (byte)(writeValue >> 8);        // 值高字节
            request[5] = (byte)(writeValue & 0xFF);      // 值低字节

            // 计算 CRC，低字节在前
            ushort crc = ModbusUtil.CalculateCrc(request, 6);
            request[6] = (byte)(crc & 0xFF);             // CRC 低字节
            request[7] = (byte)(crc >> 8);               // CRC 高字节

            return request;
        }
        else if (functionCode == 0x06)  // 写单寄存器 (Write Single Register)
        {
            // 功能码 0x06 格式: SlaveId(1) + FunctionCode(1) + Address(2) + Value(2) + CRC(2)
            byte[] request = new byte[8];
            request[0] = config.SlaveId;
            request[1] = functionCode;
            request[2] = (byte)(startAddress >> 8);      // 地址高字节
            request[3] = (byte)(startAddress & 0xFF);    // 地址低字节
            request[4] = (byte)(writeValue >> 8);        // 值高字节
            request[5] = (byte)(writeValue & 0xFF);      // 值低字节

            // 计算 CRC，低字节在前
            ushort crc = ModbusUtil.CalculateCrc(request, 6);
            request[6] = (byte)(crc & 0xFF);             // CRC 低字节
            request[7] = (byte)(crc >> 8);               // CRC 高字节

            return request;
        }
        else  // 读数据 (0x03, 0x04)
        {
            ushort quantity = config.DataType == 0 ? (ushort)1 : (ushort)2;  // int16=1个寄存器, int32=2个寄存器
            return ModbusUtil.CreateModbusRequest(config.SlaveId, functionCode, startAddress, quantity);
        }
    }

    /// <summary>
    /// 从响应帧中提取数据
    /// 根据数据类型自动处理 int16 或 int32
    /// </summary>
    private static int ExtractValue(byte[] response, byte functionCode, int dataType)
    {
        if (functionCode == 0x04 || functionCode == 0x03)  // 读寄存器
        {
            // 根据数据类型判断是int16还是int32
            if (dataType == 0)  // int16
            {
                short value = (short)((response[3] << 8) | response[4]);
                return value;
            }
            else  // int32
            {
                int value = (int)((response[3] << 24) | (response[4] << 16) | (response[5] << 8) | response[6]);
                return value;
            }
        }
        else if (functionCode == 0x05 || functionCode == 0x06)  // 写线圈或写寄存器
        {
            // 返回写入的值 (Address 高字节全为操作的值)
            return (response[4] << 8) | response[5];
        }

        return 0;
    }

    /// <summary>
    /// 关闭所有打开的串口
    /// </summary>
    public static void CloseAllPorts()
    {
        lock (_portLock)
        {
            foreach (var port in _ports.Values)
            {
                if (port.IsOpen)
                {
                    port.Close();
                    Console.WriteLine($"[清理] 关闭串口: {port.PortName}");
                }
                port.Dispose();
            }
            _ports.Clear();
            Console.WriteLine("[清理] ✓ 所有串口已关闭\n");
        }
    }
}
