# Modbus 传感器测试系统

## 项目功能

本系统用于通过Modbus RTU协议进行多传感器通讯和数据处理。

### 核心功能

1. **Modbus通讯方法** - `ModbusEngine.ExecuteModbus()`
   - 传入参数：通讯配置、功能码、写入值
   - 返回参数：读取值
   - 当功能码为读取时，忽略写入值

2. **逻辑判断方法** - `LogicJudgment.Execute()`
   - 传入参数：上限、下限、偏移量、实际值、指令
   - 返回参数：结论、位移
   - 支持两种指令：
	 - `"j"`（校准）：将实际值用于校准
	 - `"run"`（运行）：计算位移并判断是否在范围内

3. **单步运行方法** - `SensorApplication.SingleStep()`
   - 读取LR400（轴向传感器）
   - 读取WTX-J200（法向传感器）
   - 执行逻辑判断
   - 返回两个结论的元组

4. **校准方法** - `SensorApplication.Calibrate()`
   - 读取两个传感器
   - 将当前值写入偏移量以完成校准
   - 校准后，位移值应为0

## 项目结构

```
pro/
├── Program.cs                    # 主程序和用户界面
├── ModbusConfig.cs              # Modbus通讯配置类
├── ModbusEngine.cs              # Modbus通讯引擎
├── ModbusUtil.cs                # Modbus工具（CRC计算等）
├── LogicJudgment.cs             # 逻辑判断引擎
├── SensorApplication.cs         # 传感器应用层
├── SensorConfigManager.cs       # 传感器配置管理器
└── pro.csproj                   # 项目文件
```

## 使用说明

### 启动程序

运行程序后会显示菜单：
```
┌─────────────────────────────────────────────────────────┐
│         【传感器测试程序】                             │
│  支持: LR400(轴向) + WTX-J200(法向)                   │
│  命令: j=校准, run=单步运行, exit=退出               │
└─────────────────────────────────────────────────────────┘
```

### 命令说明

- **j**：执行校准
  - 读取两个传感器的当前值
  - 将这些值设置为新的偏移量
  - 之后的测量将以此为参考零点

- **run**：执行单步运行
  - 读取两个传感器数值
  - 计算相对于偏移量的位移
  - 判断位移是否在设定范围内
  - 返回综合结论

- **exit**：退出程序

## 现有传感器配置

### LR400（轴向传感器）
- 从站地址（Slave）：10
- 起始地址：0x0000
- 数据类型：int32（2个寄存器）
- 分辨率：0.1 mm/bit
- 测量范围：[-10.0, 10.0] mm

### WTX-J200（法向传感器）
- 从站地址（Slave）：9
- 起始地址：0x0064
- 数据类型：int16（1个寄存器）
- 分辨率：0.01 mm/bit
- 测量范围：[-5.0, 5.0] mm
- 格式示例：接收`09 04 02 09 48 5E 97`表示度数为23.76mm

### 通讯参数（两个传感器相同）
- 端口：COM7
- 波特率：38400
- 数据位：8
- 停止位：1
- 校验位：无
- 超时：500ms

## Modbus 响应格式

系统能够自动处理不同数据类型的响应长度：

### 响应格式说明
- **响应帧结构**: `SlaveId(1) + FunctionCode(1) + ByteCount(1) + Data(n) + CRC(2)`

#### int16 数据（WTX-J200）
- 数据字节: 2
- 总响应长度: **7 字节**
- 例: `09 04 02 09 48 5E 97` → 23.76mm ✓

#### int32 数据（LR400）
- 数据字节: 4
- 总响应长度: **9 字节**
- 例: `0A 04 04 XXXX XXXX YYYY YYYY`

#### 写入寄存器
- 总响应长度: **8 字节**

**关键**: 系统根据 `ModbusConfig.DataType` 自动调整期望的响应长度

## 扩展指南 - 添加第三个传感器

当需要添加第三个传感器时，按以下步骤操作：

### 1. 在 `SensorConfigManager.cs` 中添加配置

```csharp
public static readonly ModbusConfig ConfigThird = new()
{
	SlaveId = XX,              // 从站地址，例如：11
	PortName = "COM7",         // 使用同一端口
	BaudRate = 38400,
	ReadTimeout = 500,
	WriteTimeout = 500,
	StartAddress = 0xXXXX,     // 寄存器起始地址
	DataType = X               // 0=int16, 1=int32
};
```

### 2. 在 `SensorApplication.cs` 中添加字段和方法

```csharp
// 添加新的配置和参数
private readonly ModbusConfig _configThird;
private int _offsetThird = 0;
private double _upperLimitThird = XX.0;
private double _lowerLimitThird = -XX.0;
private const double RESOLUTION_THIRD = X.XX;

// 在构造函数中初始化
public SensorApplication()
{
	_configAxial = SensorConfigManager.ConfigAxial;
	_configNormal = SensorConfigManager.ConfigNormal;
	_configThird = SensorConfigManager.ConfigThird;  // 添加此行
}

// 在 SingleStep() 和 Calibrate() 方法中添加相应的读取和判断逻辑
```

### 3. 更新主程序 `Program.cs`

在显示菜单和结果时包含第三个传感器的信息。

### 4. 测试扩展

- 验证新传感器能正确通讯
- 检查校准和运行功能
- 确保 CRC 校验正确

## 关键代码示例

### 执行Modbus通讯
```csharp
int rawValue = ModbusEngine.ExecuteModbus(config, 0x04);  // 0x04=读输入寄存器
double mmValue = rawValue * resolution;
```

### 执行逻辑判断
```csharp
// 运行模式
var result = LogicJudgment.Execute(
	upperLimit: 10.0,
	lowerLimit: -10.0,
	offset: currentOffset,
	actualValue: sensorValue,
	command: "run",
	resolution: 0.1
);

bool isInRange = result.Conclusion;
double displacement = result.Displacement;

// 校准模式
var calibResult = LogicJudgment.Execute(
	upperLimit, lowerLimit, offset, sensorValue, "j", resolution
);
offset = sensorValue;  // 更新偏移量
```

## 数据流

```
主程序 (Program.cs)
	↓
SensorApplication (业务逻辑层)
	↓
ModbusEngine (通讯层) ← → 硬件 (传感器)
	↓
LogicJudgment (数据处理)
	↓
结果返回给用户
```

## 注意事项

1. **偏移量管理**：偏移量存储原始值，不是mm值。位移计算在MM层进行。
2. **CRC校验**：所有Modbus通讯都会自动验证CRC-16校验码。
3. **超时处理**：通讯超时会抛出异常，由调用者捕获处理。
4. **端口管理**：同一端口上可以管理多个从站，系统自动复用连接。
5. **线程安全**：所有Modbus操作都用锁保护，支持并发调用。

## 故障排查

- **通讯失败**：检查串口连接和波特率配置
- **CRC错误**：检查传感器输出格式
- **超时**：增加超时时间或检查传感器响应
- **范围判断失败**：检查分辨率和偏移量配置
