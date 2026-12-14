using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SPDAgent.Contracts;
using SPDAgentTest.Data;
using SPDAgentTest.Services;

namespace SPDAgentTest.Controllers;

/// <summary>供应商履约概览接口。</summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
[Produces("application/json")]
public class SuppliersController : ControllerBase
{
    private readonly SPDDbContext _dbContext;
    private readonly ISpdDataQueryService _queryService;

    public SuppliersController(SPDDbContext dbContext, ISpdDataQueryService queryService)
    {
        _dbContext = dbContext;
        _queryService = queryService;
    }

    /// <summary>获取新增/编辑耗材表单使用的供应商下拉选项。</summary>
    [HttpGet("options")]
    [ProducesResponseType(typeof(IReadOnlyList<SupplierOptionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<SupplierOptionDto>>> GetOptions(
        [FromQuery] long? hospitalId,
        CancellationToken cancellationToken)
    {
        if (hospitalId is <= 0)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "院区参数无效",
                Detail = "hospitalId 必须大于 0。"
            });
        }

        var query = _dbContext.Suppliers
            .AsNoTracking()
            .Where(item => !item.IsDeleted);
        if (hospitalId.HasValue)
        {
            query = query.Where(item => item.HospitalId == hospitalId.Value);
        }

        var suppliers = await query
            .OrderBy(item => item.SupplierName)
            .Select(item => new SupplierOptionDto(item.Id, item.SupplierName))
            .ToListAsync(cancellationToken);

        return Ok(suppliers);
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
