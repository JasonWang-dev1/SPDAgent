namespace SPDAgent.Web.Models;

/// <summary>看板时间范围</summary>
public enum SpdRange
{
    /// <summary>今日</summary>
    Today,

    /// <summary>近 7 日</summary>
    Week,

    /// <summary>近 30 日</summary>
    Month
}

/// <summary>指标环比方向</summary>
public enum MetricTrend
{
    Up,
    Down,
    Flat
}

/// <summary>预警级别</summary>
public enum AlertSeverity
{
    /// <summary>紧急：已影响临床供应</summary>
    Critical,

    /// <summary>警告：需在 72 小时内处理</summary>
    Warning,

    /// <summary>提示：纳入补货计划</summary>
    Info
}
