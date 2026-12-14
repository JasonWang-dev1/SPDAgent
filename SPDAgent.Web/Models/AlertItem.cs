namespace SPDAgent.Web.Models;

/// <summary>库存 / 效期预警。</summary>
public record AlertItem(
    long MaterialId,
    string Code,
    string Name,
    string Kind,
    AlertSeverity Severity,
    string Message,
    decimal Stock,
    decimal SafetyStock,
    int? DaysToExpiry,
    string Suggestion,
    decimal ExposureValue)
{
    /// <summary>库存覆盖率百分比。</summary>
    public double Coverage => SafetyStock <= 0
        ? 100
        : Math.Round((double)(Stock * 100m / SafetyStock), 1);
}