namespace SPDAgent.Web.Models;

/// <summary>一次看板查询返回的全部视图数据。</summary>
public record DashboardSnapshot(
    SpdRange Range,
    string RangeLabel,
    DateTimeOffset GeneratedAt,
    IReadOnlyList<KpiMetric> Kpis,
    IReadOnlyList<string> FlowLabels,
    IReadOnlyList<TrendSeries> FlowSeries,
    IReadOnlyList<SliceItem> CategoryShares,
    IReadOnlyList<RankItem> DepartmentRanking,
    GaugeMetric Turnover,
    IReadOnlyList<AlertItem> Alerts,
    IReadOnlyList<LiveEvent> LiveEvents,
    IReadOnlyList<HeatCell> StockHeat,
    IReadOnlyList<string> Insights);