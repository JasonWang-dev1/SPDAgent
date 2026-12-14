namespace SPDAgent.Web.Models;

/// <summary>供应商履约概览。</summary>
public record SupplierItem(
    long Id,
    string Name,
    decimal AmountShare,
    double? OnTimeRate,
    double? PassRate,
    int SkuCount,
    int DeliveryDelayCount,
    string Status);