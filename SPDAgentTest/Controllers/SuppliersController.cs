using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SPDAgent.Contracts;
using SPDAgentTest.Services;

namespace SPDAgentTest.Controllers;

/// <summary>供应商履约概览接口。</summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
[Produces("application/json")]
public class SuppliersController : ControllerBase
{
    private readonly ISpdDataQueryService _queryService;

    public SuppliersController(ISpdDataQueryService queryService)
    {
        _queryService = queryService;
    }

    /// <summary>获取供应商供货金额、品规数和可观测履约指标。</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<SupplierDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SupplierDto>>> Get(
        [FromQuery] long? hospitalId = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _queryService.GetSuppliersAsync(hospitalId, cancellationToken));
    }
}