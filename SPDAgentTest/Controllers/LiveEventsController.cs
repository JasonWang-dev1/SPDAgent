using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SPDAgent.Contracts;
using SPDAgentTest.Services;

namespace SPDAgentTest.Controllers;

/// <summary>真实出入库事件接口。</summary>
[ApiController]
[Authorize]
[Route("api/live-events")]
[Produces("application/json")]
public class LiveEventsController : ControllerBase
{
    private readonly ISpdDataQueryService _queryService;

    public LiveEventsController(ISpdDataQueryService queryService)
    {
        _queryService = queryService;
    }

    /// <summary>获取最近出入库事件。</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<LiveEventDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LiveEventDto>>> Get(
        [FromQuery] long? hospitalId = null,
        [FromQuery] int limit = 12,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _queryService.GetLiveEventsAsync(hospitalId, limit, cancellationToken));
    }
}