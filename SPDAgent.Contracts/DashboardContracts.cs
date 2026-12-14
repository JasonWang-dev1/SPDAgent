namespace SPDAgent.Contracts;

/// <summary>看板时间范围。</summary>
public enum SpdTimeRange
{
    Today,
    Week,
    Month
}

/// <summary>业务预警级别。</summary>
public enum BusinessAlertLevel
{
    Critical,
    Warning,
    Info
}

/// <summary>指标趋势。</summary>
public enum BusinessMetricTrend
{
    Up,
    Down,
    Flat
}

/// <summary>关键指标。</summary>
public sealed record KpiDto(
    string Key,
    string Label,
    string ValueText,
    string Unit,
    double Delta,
    BusinessMetricTrend Trend,
    bool DeltaGood,
    string Footnote,
    IReadOnlyList<double> Spark);

/// <summary>趋势序列，不包含前端主题色。</summary>
public sealed record TrendSeriesDto(string Name, IReadOnlyList<double> Values);

/// <summary>通用名称/数值项。</summary>
public sealed record NamedValueDto(string Label, double Value);

/// <summary>排行项。</summary>
public sealed record RankingDto(string Label, double Value, string Unit, string Sub);

/// <summary>库存周转指标。</summary>
public sealed record TurnoverDto(
    double? AverageDays,
    double TargetDays,
    int MaterialCount,
    string Caption);

/// <summary>库存或效期预警。</summary>
public sealed record AlertDto(
    long MaterialId,
    string Code,
    string Name,
    string Kind,
    BusinessAlertLevel Severity,
    string Message,
    decimal Stock,
    decimal SuggestedSafetyStock,
    int? DaysToExpiry,
    string Suggestion,
    decimal ExposureValue);

/// <summary>预警页汇总。</summary>
public sealed record AlertOverviewDto(
    IReadOnlyList<AlertDto> Items,
    decimal ExposureValue,
    DateTimeOffset GeneratedAt);

/// <summary>真实出入库事件。</summary>
public sealed record LiveEventDto(
    DateTime At,
    string Kind,
    string Title,
    string Detail,
    BusinessAlertLevel Severity);

/// <summary>作业热力单元。</summary>
public sealed record HeatCellDto(int Row, int Column, double Intensity);

/// <summary>看板聚合响应。</summary>
public sealed record DashboardResponse(
    SpdTimeRange Range,
    string RangeLabel,
    DateTimeOffset GeneratedAt,
    IReadOnlyList<KpiDto> Kpis,
    IReadOnlyList<string> FlowLabels,
    IReadOnlyList<TrendSeriesDto> FlowSeries,
    IReadOnlyList<NamedValueDto> CategoryShares,
    IReadOnlyList<RankingDto> DepartmentRanking,
    TurnoverDto Turnover,
    IReadOnlyList<AlertDto> Alerts,
    IReadOnlyList<LiveEventDto> LiveEvents,
    IReadOnlyList<HeatCellDto> StockHeat,
    IReadOnlyList<string> Insights);

/// <summary>供应商履约概览。</summary>
public sealed record SupplierDto(
    long Id,
    string Name,
    decimal AmountShare,
    double? OnTimeRate,
    double? PassRate,
    int SkuCount,
    int DeliveryDelayCount,
    string Status);

/// <summary>服务健康状态。</summary>
public sealed record HealthResponse(
    string Status,
    string Service,
    bool DatabaseAvailable,
    DateTimeOffset CheckedAt,
    string? Message = null);
