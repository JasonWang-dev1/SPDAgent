using System.ComponentModel.DataAnnotations;

namespace SPDAgent.Contracts;

/// <summary>耗材档案统一响应。</summary>
public sealed record ConsumableDto(
    long Id,
    string Code,
    string Name,
    string Brand,
    string Specification,
    string Unit,
    string Category,
    string Manufacturer,
    string RegistrationNo,
    string Supplier,
    decimal Price,
    decimal StockQuantity,
    decimal SuggestedSafetyStock,
    DateOnly? ExpiryDate,
    int? TurnoverDays,
    decimal MonthlyOut,
    bool IsLowStock);

/// <summary>耗材列表整体统计，不受当前页影响。</summary>
public sealed record ConsumableSummaryDto(
    int TotalCount,
    decimal StockValue,
    int LowStockCount,
    double? AverageTurnoverDays);

/// <summary>耗材分页列表及筛选元数据。</summary>
public sealed record ConsumableListResponse(
    IReadOnlyList<ConsumableDto> Items,
    int Page,
    int PageSize,
    int TotalCount,
    ConsumableSummaryDto Summary,
    IReadOnlyList<string> Categories);

/// <summary>院区下拉选项。</summary>
public sealed record HospitalOptionDto(long Id, string Name);

/// <summary>供应商下拉选项。</summary>
public sealed record SupplierOptionDto(long Id, string Name);

/// <summary>新增耗材主数据请求。仅允许写入主数据白名单字段。</summary>
public class CreateConsumableRequest
{
    [Range(1, long.MaxValue)]
    public long HospitalId { get; init; } = 1;

    [Required, StringLength(500)]
    public string MaterialName { get; init; } = string.Empty;

    [StringLength(100)]
    public string? Brand { get; init; }

    [StringLength(200)]
    public string? SpecModel { get; init; }

    [StringLength(100)]
    public string? MaterialType { get; init; }

    [Range(1, long.MaxValue, ErrorMessage = "供应商 ID 必须大于 0。")]
    public long? SupplierId { get; init; }

    [StringLength(128)]
    public string? RegisterNo { get; init; }

    [StringLength(500)]
    public string? StorageCondition { get; init; }

    [StringLength(64)]
    public string? ValidPeriod { get; init; }

    public string? Remark { get; init; }
}

/// <summary>更新耗材主数据请求。</summary>
public sealed class UpdateConsumableRequest : CreateConsumableRequest
{
}
