namespace pro;

/// <summary>
/// 逻辑判断引擎
/// 支持校准（j）和判断（run）两种模式
/// </summary>
public class LogicJudgment
{
    /// <summary>
    /// 结果类
    /// </summary>
    public class Result
    {
        /// <summary>位移值</summary>
        public double Displacement { get; set; }

        /// <summary>判断结论（run 模式时有效）</summary>
        public bool Conclusion { get; set; }

        public override string ToString()
        {
            return $"Displacement={Displacement:F2} mm, Conclusion={Conclusion}";
        }
    }

    /// <summary>
    /// 执行逻辑判断
    /// </summary>
    /// <param name="upperLimit">上限</param>
    /// <param name="lowerLimit">下限</param>
    /// <param name="offset">当前偏移量（用原始值比较）</param>
    /// <param name="actualValue">实际测量值（原始值）</param>
    /// <param name="command">"j"=校准, "run"=判断</param>
    /// <param name="resolution">分辨率（用于转换为 mm）</param>
    /// <returns>位移和结论</returns>
    public static Result Execute(
        double upperLimit,
        double lowerLimit,
        double offset,
        int actualValue,
        string command,
        double resolution)
    {
        var result = new Result();

        if (command.ToLower() == "j")
        {
            // 校准模式：将实际值作为新的偏移量
            // 返回当前实际值转换为 mm 的值
            result.Displacement = actualValue * resolution;
            return result;

        }
        else if (command.ToLower() == "run")
        {
            // 运行模式：计算位移=实际值-偏移量，判断是否在范围内
            double displacementRaw = actualValue - offset;
            result.Displacement = displacementRaw * resolution;
            result.Conclusion = result.Displacement >= lowerLimit && result.Displacement <= upperLimit;
            return result;
        }
        else
        {
            throw new ArgumentException($"未知的命令: {command}");
        }
    }
}
