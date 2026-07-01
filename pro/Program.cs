using pro;

Console.WriteLine("╔═══════════════════════════════════════════════════════════════════════════════╗");
Console.WriteLine("║         【传感器测试程序】                             ║");
Console.WriteLine("║  支持: LR400(轴向) + WTX-J200(法向) + 4DI/4DO 数字量模块     ║");
Console.WriteLine("║  命令: j=校准, run=单步运行, start/stop=DI/DO轮询, exit=退出  ║");
Console.WriteLine("╚═══════════════════════════════════════════════════════════════════════════════╝\n");

var app = new SensorApplication();
var ioManager = new DigitalIOManager(app);
// 初始化 API 层，GUI 可通过 ApiLayer 调用公开的设置/命令/读取方法
ApiLayer.Initialize(app, ioManager);

try
{
    while (true)
    {
        Console.WriteLine("请输入命令 (j/run/start/stop/exit): ");
        Console.Write("> ");

        string? input = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(input))
            continue;

        string command = input.ToLower().Trim();

        switch (command)
        {
            case "j":
                try
                {
                    app.Calibrate();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"✗ 校准错误: {ex.Message}\n");
                    try
                    {
                        ioManager.TriggerFailOutputs();
                        Console.WriteLine($"? TriggerFailOutputs called: 校准失败 - {ex.Message}\n");
                    }
                    catch { /* 忽略二次错误 */ }
                }
                break;

            case "run":
                try
                {
                    var (axialConclusion, normalConclusion) = app.SingleStep();
                    bool result = axialConclusion && normalConclusion;
                    Console.WriteLine("【最终结果】");
                    Console.WriteLine($"轴向判断: {(axialConclusion ? "✓ PASS" : "✗ FAIL")}");
                    Console.WriteLine($"法向判断: {(normalConclusion ? "✓ PASS" : "✗ FAIL")}");
                    Console.WriteLine($"综合结论: {(result ? "✓ TRUE (通过)" : "✗ FALSE (失败)")}\n");

                    if (!result)
                    {
                        try
                        {
                            ioManager.TriggerFailOutputs();
                            Console.WriteLine($"? TriggerFailOutputs called: run 返回 FALSE (轴向:{axialConclusion}, 法向:{normalConclusion})\n");
                        }
                        catch { /* 忽略二次错误 */ }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"✗ 运行错误: {ex.Message}\n");
                    try
                    {
                        ioManager.TriggerFailOutputs();
                        Console.WriteLine($"? TriggerFailOutputs called: 运行异常 - {ex.Message}\n");
                    }
                    catch { }
                }
                break;

            case "start":
                ioManager.Start();
                break;

            case "debug":
                try
                {
                    string info = ioManager.GetDebugInfo();
                    Console.WriteLine("--- DEBUG INFO ---");
                    Console.WriteLine(info + "\n");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"✗ DEBUG 失败: {ex.Message}\n");
                }
                break;
            case "readdi":
                try
                {
                    ushort raw = ioManager.GetRawDIValue();
                    Console.WriteLine($"RawDI: 0x{raw:X4}");
                    Console.WriteLine();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"✗ READDI 失败: {ex.Message}\n");
                }
                break;

            case "stop":
                ioManager.Stop();
                break;

            case "exit":
                Console.WriteLine("\n程序退出...");
                goto exit_program;

            default:
                Console.WriteLine("✗ 未知命令，请输入 j、run、start、stop 或 exit\n");
                break;
        }
    }

    exit_program:
    ;
}
finally
{
    Console.WriteLine("清理资源...");
    ioManager.Stop();
    ModbusEngine.CloseAllPorts();
    Console.WriteLine("程序已关闭");
}
