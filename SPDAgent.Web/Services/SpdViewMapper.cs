using SPDAgent.Contracts;
using SPDAgent.Web.Models;

namespace SPDAgent.Web.Services;

/// <summary>将 API 契约映射为 Web 视图模型，并集中维护前端主题色。</summary>
public static class SpdViewMapper
{
    private static readonly string[] CategoryColors =
    [
        "#23E0C4", "#7C9CF5", "#F5B451", "#FF6B7A", "#9B8CFF", "#4ED08A"
    ];

    public static DashboardSnapshot ToSnapshot(DashboardResponse source)
    {
        return new DashboardSnapshot(
            Range: source.Range switch
            {
                SpdTimeRange.Week => SpdRange.Week,
                SpdTimeRange.Month => SpdRange.Month,
                _ => SpdRange.Today
            },
            RangeLabel: source.RangeLabel,
            GeneratedAt: source.GeneratedAt,
            Kpis: source.Kpis.Select(ToKpi).ToList(),
            FlowLabels: source.FlowLabels,
            FlowSeries: source.FlowSeries.Select(series => new TrendSeries(
                series.Name,
                series.Name == "入库" ? "#23E0C4" : "#7C9CF5",
                series.Values)).ToList(),
            CategoryShares: source.CategoryShares
                .Select((item, index) => new SliceItem(item.Label, item.Value, CategoryColors[index % CategoryColors.Length]))
                .ToList(),
            DepartmentRanking: source.DepartmentRanking
                .Select(item => new RankItem(item.Label, item.Value, item.Unit, item.Sub))
                .ToList(),
            Turnover: ToTurnover(source.Turnover),
            Alerts: source.Alerts.Select(ToAlert).ToList(),
            LiveEvents: source.LiveEvents.Select(ToLiveEvent).ToList(),
            StockHeat: source.StockHeat
                .Select(cell => new HeatCell(cell.Row, cell.Column, cell.Intensity))
                .ToList(),
            Insights: source.Insights);
    }

    public static ConsumableInfo ToConsumable(ConsumableDto source) => new()
    {
        Id = source.Id,
        Code = source.Code,
        Name = source.Name,
        Brand = source.Brand,
        Specification = source.Specification,
        Unit = source.Unit,
        Category = source.Category,
        Manufacturer = source.Manufacturer,
        RegistrationNo = source.RegistrationNo,
        Supplier = source.Supplier,
        Price = source.Price,
        StockQuantity = source.StockQuantity,
        SafetyStock = source.SuggestedSafetyStock,
        ExpiryDate = source.ExpiryDate,
        TurnoverDays = source.TurnoverDays,
        MonthlyOut = source.MonthlyOut,
        IsLowStock = source.IsLowStock
    };

    public static AlertItem ToAlert(AlertDto source) => new(
        MaterialId: source.MaterialId,
        Code: source.Code,
        Name: source.Name,
        Kind: source.Kind,
        Severity: source.Severity switch
        {
            BusinessAlertLevel.Critical => AlertSeverity.Critical,
            BusinessAlertLevel.Warning => AlertSeverity.Warning,
            _ => AlertSeverity.Info
        },
        Message: source.Message,
        Stock: source.Stock,
        SafetyStock: source.SuggestedSafetyStock,
        DaysToExpiry: source.DaysToExpiry,
        Suggestion: source.Suggestion,
        ExposureValue: source.ExposureValue);

    public static SupplierItem ToSupplier(SupplierDto source) => new(
        Id: source.Id,
        Name: source.Name,
        AmountShare: source.AmountShare,
        OnTimeRate: source.OnTimeRate,
        PassRate: source.PassRate,
        SkuCount: source.SkuCount,
        DeliveryDelayCount: source.DeliveryDelayCount,
        Status: source.Status);

    private static KpiMetric ToKpi(KpiDto source) => new(
        Key: source.Key,
        Label: source.Label,
        ValueText: source.ValueText,
        Unit: source.Unit,
        Delta: source.Delta,
        Trend: source.Trend switch
        {
            BusinessMetricTrend.Up => MetricTrend.Up,
            BusinessMetricTrend.Down => MetricTrend.Down,
            _ => MetricTrend.Flat
        },
        DeltaGood: source.DeltaGood,
        Footnote: source.Footnote,
        Accent: source.Key switch
        {
            "out" => "#23E0C4",
            "in" => "#7C9CF5",
            "turn" => "#F5B451",
            "alert" => "#FF6B7A",
            _ => "#9B8CFF"
        },
        Spark: source.Spark);

    private static GaugeMetric ToTurnover(TurnoverDto source)
    {
        var target = source.TargetDays > 0 ? source.TargetDays : 21;
        var percent = source.AverageDays.HasValue
            ? Math.Clamp(source.AverageDays.Value <= 0 ? 100 : target / source.AverageDays.Value * 100, 0, 100)
            : 0;

        return new GaugeMetric(
            Label: "平均周转",
            Percent: percent,
            ValueText: source.AverageDays.HasValue ? $"{source.AverageDays.Value:0.0} 天" : "--",
            Caption: source.Caption,
            Ticks: ["0 天", $"{target:0} 天目标", "45 天"]);
    }

    private static LiveEvent ToLiveEvent(LiveEventDto source) => new(
        source.At,
        source.Kind,
        source.Title,
        source.Detail,
        source.Severity switch
        {
            BusinessAlertLevel.Critical => AlertSeverity.Critical,
            BusinessAlertLevel.Warning => AlertSeverity.Warning,
            _ => AlertSeverity.Info
        });
}
