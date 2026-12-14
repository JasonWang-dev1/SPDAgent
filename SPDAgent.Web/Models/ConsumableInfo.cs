namespace SPDAgent.Web.Models;

/// <summary>耗材档案，由共享 API DTO 映射而来。</summary>
public class ConsumableInfo
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Specification { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Manufacturer { get; set; } = string.Empty;
    public string RegistrationNo { get; set; } = string.Empty;
    public string Supplier { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal StockQuantity { get; set; }
    public decimal SafetyStock { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public int? TurnoverDays { get; set; }
    public decimal MonthlyOut { get; set; }
    public bool IsLowStock { get; set; }

    /// <summary>库存健康度（0~100），按安全库存两倍作为理想库存上限估算。</summary>
    public int HealthScore => SafetyStock <= 0
        ? 100
        : Math.Clamp((int)Math.Round(StockQuantity * 100m / (SafetyStock * 2m)), 0, 100);
}
