namespace SPDAgent.Web.Models;

/// <summary>趋势图数据序列</summary>
/// <param name="Name">序列名称</param>
/// <param name="Color">序列颜色</param>
/// <param name="Values">按时间顺序排列的数值</param>
public record TrendSeries(string Name, string Color, IReadOnlyList<double> Values);

/// <summary>占比图切片</summary>
/// <param name="Label">名称</param>
/// <param name="Value">数值（用于计算占比）</param>
/// <param name="Color">颜色</param>
public record SliceItem(string Label, double Value, string Color);

/// <summary>横向排行条目</summary>
/// <param name="Label">名称</param>
/// <param name="Value">数值</param>
/// <param name="Unit">单位</param>
/// <param name="Sub">辅助说明</param>
public record RankItem(string Label, double Value, string Unit, string Sub);

/// <summary>仪表指标</summary>
/// <param name="Label">名称</param>
/// <param name="Percent">完成度百分比（0~100）</param>
/// <param name="ValueText">主数值文本</param>
/// <param name="Caption">辅助说明</param>
/// <param name="Ticks">刻度说明</param>
public record GaugeMetric(string Label, double Percent, string ValueText, string Caption, IReadOnlyList<string> Ticks);

/// <summary>库存活跃度热力单元</summary>
/// <param name="Row">行（周几）</param>
/// <param name="Column">列（时段）</param>
/// <param name="Intensity">活跃强度 0~1</param>
public record HeatCell(int Row, int Column, double Intensity);
