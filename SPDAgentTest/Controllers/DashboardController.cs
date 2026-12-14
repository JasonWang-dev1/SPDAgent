using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SPDAgent.Contracts;
using SPDAgentTest.Services;

namespace SPDAgentTest.Controllers;

/// <summary>看板聚合接口。</summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
[Produces("application/json")]
public class DashboardController : ControllerBase
{
    private readonly ISpdDataQueryService _queryService;

    public DashboardController(ISpdDataQueryService queryService)
    {
        _queryService = queryService;
    }

    /// <summary>获取指定时间范围的看板聚合数据。</summary>
    [HttpGet]
    [ProducesResponseType(typeof(DashboardResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardResponse>> Get(
        [FromQuery] SpdTimeRange range = SpdTimeRange.Today,
        [FromQuery] long? hospitalId = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _queryService.GetDashboardAsync(range, hospitalId, cancellationToken));
    }
}