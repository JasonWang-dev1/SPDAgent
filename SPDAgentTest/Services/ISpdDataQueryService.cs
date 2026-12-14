using SPDAgent.Contracts;

namespace SPDAgentTest.Services;

/// <summary>SPD 查询与聚合应用服务。</summary>
public interface ISpdDataQueryService
{
    Task<ConsumableListResponse> GetConsumablesAsync(ConsumableQuery query, CancellationToken cancellationToken);
    Task<ConsumableDto?> GetConsumableAsync(long id, CancellationToken cancellationToken);
    Task<DashboardResponse> GetDashboardAsync(SpdTimeRange range, long? hospitalId, CancellationToken cancellationToken);
    Task<AlertOverviewDto> GetAlertsAsync(long? hospitalId, CancellationToken cancellationToken);
    Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(long? hospitalId, CancellationToken cancellationToken);
    Task<IReadOnlyList<LiveEventDto>> GetLiveEventsAsync(long? hospitalId, int limit, CancellationToken cancellationToken);
    Task<bool> CanConnectAsync(CancellationToken cancellationToken);
}
