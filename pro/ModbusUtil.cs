namespace pro;

/// <summary>
/// Modbus RTU 通讯工具类
/// </summary>
public static class ModbusUtil
{
    /// <summary>
    /// CRC-16/Modbus 校验计算（低字节在前发送）
    /// </summary>
    public static ushort CalculateCrc(byte[] data, int length)
    {
        ushort crc = 0xFFFF;
        for (int i = 0; i < length; i++)
        {
            crc ^= data[i];
            for (int j = 0; j < 8; j++)
            {
                if ((crc & 0x0001) != 0)
                {
                    crc >>= 1;
                    crc ^= 0xA001;
                }
                else
                {
                    crc >>= 1;
                }
            }
        }
        return crc;
    }

    /// <summary>
    /// 创建 Modbus RTU 请求帧
    /// </summary>
    /// <param name="slaveId">从站地址</param>
    /// <param name="functionCode">功能码（0x03 读保持寄存器、0x04 读输入寄存器、0x06 写单个寄存器）</param>
    /// <param name="startAddress">起始寄存器地址</param>
    /// <param name="quantity">寄存器数量（读取）或写入值（单寄存器写入）</param>
    public static byte[] CreateModbusRequest(byte slaveId, byte functionCode, ushort startAddress, ushort quantity)
    {
        byte[] request = new byte[8];
        request[0] = slaveId;
        request[1] = functionCode;
        request[2] = (byte)(startAddress >> 8);     // 地址高字节
        request[3] = (byte)(startAddress & 0xFF);   // 地址低字节
        request[4] = (byte)(quantity >> 8);         // 数量/值高字节
        request[5] = (byte)(quantity & 0xFF);       // 数量/值低字节

        // 计算 CRC，低字节在前
        ushort crc = CalculateCrc(request, 6);
        request[6] = (byte)(crc & 0xFF);            // CRC 低字节
        request[7] = (byte)(crc >> 8);              // CRC 高字节

        return request;
    }

    /// <summary>
    /// 验证 Modbus 响应帧
    /// </summary>
    public static bool VerifyResponse(byte[] response, int responseLength)
    {
        if (responseLength < 3)
            return false;

        // 检查 CRC
        ushort receivedCrc = (ushort)((response[responseLength - 1] << 8) | response[responseLength - 2]);
        ushort calculatedCrc = CalculateCrc(response, responseLength - 2);

        if (receivedCrc != calculatedCrc)
            return false;

        // 检查功能码是否为异常响应（最高位为 0x80）
        if ((response[1] & 0x80) != 0)
            return false;

        return true;
    }

    /// <summary>
    /// 从 Modbus 响应中提取 int32 值（2 个寄存器，大端模式）
    /// </summary>
    public static int ExtractInt32(byte[] response)
    {
        // 响应格式：SlaveId(1) FunctionCode(1) ByteCount(1) Data(4) CRC(2)
        // 数据 4 个字节从 response[3] 开始
        int value = (response[3] << 24) | (response[4] << 16) | (response[5] << 8) | response[6];
        return value;
    }

    /// <summary>
    /// 从 Modbus 响应中提取 int16 值（1 个寄存器，大端模式）
    /// </summary>
    public static short ExtractInt16(byte[] response)
    {
        // 响应格式：SlaveId(1) FunctionCode(1) ByteCount(1) Data(2) CRC(2)
        // 数据 2 个字节从 response[3] 开始
        short value = (short)((response[3] << 8) | response[4]);
        return value;
    }
}
