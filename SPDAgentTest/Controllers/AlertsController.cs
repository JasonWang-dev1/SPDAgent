using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SPDAgent.Contracts;
using SPDAgentTest.Services;

namespace SPDAgentTest.Controllers;

/// <summary>库存与效期预警接口。</summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
[Produces("application/json")]
public class AlertsController : ControllerBase
{
    private readonly ISpdDataQueryService _queryService;

    public AlertsController(ISpdDataQueryService queryService)
    {
        _queryService = queryService;
    }

    /// <summary>获取全部当前预警及风险敞口。</summary>
    [HttpGet]
    [ProducesResponseType(typeof(AlertOverviewDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AlertOverviewDto>> Get(
        [FromQuery] long? hospitalId = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _queryService.GetAlertsAsync(hospitalId, cancellationToken));
    }
}