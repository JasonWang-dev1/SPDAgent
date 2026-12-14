namespace SPDAgent.Web.Models;

/// <summary>顶部关键指标卡片</summary>
/// <param name="Key">指标标识</param>
/// <param name="Label">指标名称</param>
/// <param name="ValueText">主数值</param>
/// <param name="Unit">单位</param>
/// <param name="Delta">环比变化百分比</param>
/// <param name="Trend">变化方向</param>
/// <param name="DeltaGood">该变化是否属于正向</param>
/// <param name="Footnote">补充说明</param>
/// <param name="Accent">主题色（CSS 颜色值）</param>
/// <param name="Spark">迷你趋势数据</param>
public record KpiMetric(
    string Key,
    string Label,
    string ValueText,
    string Unit,
    double Delta,
    MetricTrend Trend,
    bool DeltaGood,
    string Footnote,
    string Accent,
    IReadOnlyList<double> Spark);
