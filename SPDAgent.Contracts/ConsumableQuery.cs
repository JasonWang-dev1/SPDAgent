using System.ComponentModel.DataAnnotations;

namespace SPDAgent.Contracts;

/// <summary>耗材查询条件。</summary>
public sealed class ConsumableQuery
{
    public string? Keyword { get; init; }
    public string? Category { get; init; }
    public bool LowStockOnly { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public long? HospitalId { get; init; }
}
