using SPDAgent.Contracts;
using SPDAgent.Web.Models;

namespace SPDAgent.Web.Services;

/// <summary>Web 与 SPD API 之间的业务数据契约。</summary>
public interface ISpdDataService
{
    /// <summary>获取指定时间范围的看板数据。</summary>
    Task<DashboardSnapshot> GetDashboardAsync(
        SpdRange range,
        long? hospitalId = null,
        CancellationToken cancellationToken = default);

    /// <summary>分页查询耗材档案，筛选与汇总均在后端执行。</summary>
    Task<ConsumableListResponse> GetConsumablesAsync(
        string? keyword,
        string? category,
        bool lowStockOnly,
        int page,
        int pageSize,
        long? hospitalId = null,
        CancellationToken cancellationToken = default);

    /// <summary>获取耗材表单使用的院区下拉选项。</summary>
    Task<IReadOnlyList<HospitalOptionDto>> GetHospitalOptionsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>获取指定院区的有效供应商下拉选项。</summary>
    Task<IReadOnlyList<SupplierOptionDto>> GetSupplierOptionsAsync(
        long hospitalId,
        CancellationToken cancellationToken = default);

    /// <summary>新增耗材主数据。</summary>
    Task<ConsumableDto> CreateConsumableAsync(
        CreateConsumableRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>获取编辑耗材所需的完整主数据字段。</summary>
    Task<UpdateConsumableRequest> GetConsumableForEditAsync(
        long id,
        CancellationToken cancellationToken = default);

    /// <summary>更新耗材主数据。</summary>
    Task<ConsumableDto> UpdateConsumableAsync(
        long id,
        UpdateConsumableRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>软删除耗材主数据。</summary>
    Task DeleteConsumableAsync(
        long id,
        CancellationToken cancellationToken = default);

    /// <summary>获取库存与效期预警。</summary>
    Task<AlertOverviewDto> GetAlertsAsync(
        long? hospitalId = null,
        CancellationToken cancellationToken = default);

    /// <summary>获取供应商履约概览。</summary>
    Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(
        long? hospitalId = null,
        CancellationToken cancellationToken = default);

    /// <summary>获取最近真实出入库事件。</summary>
    Task<IReadOnlyList<LiveEventDto>> GetRecentEventsAsync(
        int limit = 12,
        long? hospitalId = null,
        CancellationToken cancellationToken = default);

    /// <summary>检查 API 与数据库连通状态。</summary>
    Task<HealthResponse> GetHealthAsync(CancellationToken cancellationToken = default);
}
