using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SPDAgent.Contracts;
using SPDAgentTest.Data;
using SPDAgentTest.Models.Entities;
using SPDAgentTest.Services;

namespace SPDAgentTest.Controllers;

/// <summary>耗材档案查询与维护接口。</summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
[Produces("application/json")]
public class ConsumablesController : ControllerBase
{
    private readonly SPDDbContext _dbContext;
    private readonly ISpdDataQueryService _queryService;

    public ConsumablesController(SPDDbContext dbContext, ISpdDataQueryService queryService)
    {
        _dbContext = dbContext;
        _queryService = queryService;
    }

    /// <summary>分页查询耗材档案。</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ConsumableListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ConsumableListResponse>> GetAll(
        [FromQuery] ConsumableQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await _queryService.GetConsumablesAsync(query, cancellationToken));
    }

    /// <summary>按主键查询耗材档案。</summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ConsumableDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConsumableDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var material = await _queryService.GetConsumableAsync(id, cancellationToken);
        return material is null
            ? NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "耗材不存在",
                Detail = $"未找到 ID 为 {id} 的耗材记录。"
            })
            : Ok(material);
    }

    /// <summary>新增耗材主数据。仅接受白名单字段。</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ConsumableDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ConsumableDto>> Create(
        [FromBody] CreateConsumableRequest request,
        CancellationToken cancellationToken)
    {
        var validationError = await ValidateRequestAsync(request, cancellationToken);
        if (validationError is not null)
        {
            return BadRequest(new ValidationProblemDetails(validationError)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "请求数据校验失败"
            });
        }

        var material = new SpdMaterialMain { HospitalId = request.HospitalId };
        ApplyRequest(material, request);
        _dbContext.SpdMaterialMains.Add(material);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = await _queryService.GetConsumableAsync(material.Id, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = material.Id }, dto);
    }

    /// <summary>更新耗材主数据。仅接受白名单字段。</summary>
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(ConsumableDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConsumableDto>> Update(
        long id,
        [FromBody] UpdateConsumableRequest request,
        CancellationToken cancellationToken)
    {
        var material = await _dbContext.SpdMaterialMains
            .FirstOrDefaultAsync(item => item.Id == id && !item.IsDeleted, cancellationToken);
        if (material is null)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "耗材不存在",
                Detail = $"未找到 ID 为 {id} 的耗材记录。"
            });
        }

        var validationError = await ValidateRequestAsync(request, cancellationToken);
        if (validationError is not null)
        {
            return BadRequest(new ValidationProblemDetails(validationError)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "请求数据校验失败"
            });
        }

        material.HospitalId = request.HospitalId;
        ApplyRequest(material, request);
        material.UpdateTime = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = await _queryService.GetConsumableAsync(material.Id, cancellationToken);
        return Ok(dto);
    }

    /// <summary>软删除耗材档案，保留追溯记录。</summary>
    [HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var material = await _dbContext.SpdMaterialMains
            .FirstOrDefaultAsync(item => item.Id == id && !item.IsDeleted, cancellationToken);
        if (material is null)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "耗材不存在",
                Detail = $"未找到 ID 为 {id} 的耗材记录。"
            });
        }

        material.IsDeleted = true;
        material.UpdateTime = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<Dictionary<string, string[]>?> ValidateRequestAsync(
        CreateConsumableRequest request,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.HospitalId <= 0)
        {
            errors[nameof(request.HospitalId)] = ["院区 ID 必须大于 0。"];
        }

        if (string.IsNullOrWhiteSpace(request.MaterialName))
        {
            errors[nameof(request.MaterialName)] = ["耗材名称不能为空。"];
        }

        if (request.SupplierId.HasValue)
        {
            var supplierExists = await _dbContext.Suppliers
                .AsNoTracking()
                .AnyAsync(item => item.Id == request.SupplierId.Value
                    && item.HospitalId == request.HospitalId
                    && !item.IsDeleted, cancellationToken);
            if (!supplierExists)
            {
                errors[nameof(request.SupplierId)] = ["供应商不存在、已停用或不属于当前院区。"];
            }
        }

        return errors.Count == 0 ? null : errors;
    }

    private static void ApplyRequest(SpdMaterialMain material, CreateConsumableRequest request)
    {
        material.MaterialName = request.MaterialName.Trim();
        material.Brand = TrimToNull(request.Brand);
        material.SpecModel = TrimToNull(request.SpecModel);
        material.MaterialType = TrimToNull(request.MaterialType);
        material.SupplierId = request.SupplierId;
        material.RegisterNo = TrimToNull(request.RegisterNo);
        material.StorageCondition = TrimToNull(request.StorageCondition);
        material.ValidPeriod = TrimToNull(request.ValidPeriod);
        material.Remark = TrimToNull(request.Remark);
    }

    private static string? TrimToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}