using System.ComponentModel.DataAnnotations;
using SPDAgent.Contracts;

namespace SPDAgent.Web.Models;

/// <summary>耗材新增/编辑表单模型，字段与 CreateConsumableRequest 保持一致。</summary>
public sealed class ConsumableFormModel
{
    [Range(1, long.MaxValue, ErrorMessage = "请选择有效的院区。")]
    public long HospitalId { get; set; }

    [Required(ErrorMessage = "请输入耗材名称。")]
    [StringLength(500, ErrorMessage = "耗材名称不能超过 500 个字符。")]
    public string MaterialName { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "品牌不能超过 100 个字符。")]
    public string? Brand { get; set; }

    [StringLength(200, ErrorMessage = "规格型号不能超过 200 个字符。")]
    public string? SpecModel { get; set; }

    [StringLength(100, ErrorMessage = "耗材分类不能超过 100 个字符。")]
    public string? MaterialType { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "所选供应商无效。")]
    public long? SupplierId { get; set; }

    [StringLength(128, ErrorMessage = "注册证号不能超过 128 个字符。")]
    public string? RegisterNo { get; set; }

    [StringLength(500, ErrorMessage = "储存条件不能超过 500 个字符。")]
    public string? StorageCondition { get; set; }

    [StringLength(64, ErrorMessage = "有效期说明不能超过 64 个字符。")]
    public string? ValidPeriod { get; set; }

    public string? Remark { get; set; }

    public static ConsumableFormModel From(CreateConsumableRequest request) => new()
    {
        HospitalId = request.HospitalId,
        MaterialName = request.MaterialName,
        Brand = request.Brand,
        SpecModel = request.SpecModel,
        MaterialType = request.MaterialType,
        SupplierId = request.SupplierId,
        RegisterNo = request.RegisterNo,
        StorageCondition = request.StorageCondition,
        ValidPeriod = request.ValidPeriod,
        Remark = request.Remark
    };

    public CreateConsumableRequest ToCreateRequest() => new()
    {
        HospitalId = HospitalId,
        MaterialName = MaterialName.Trim(),
        Brand = NormalizeOptional(Brand),
        SpecModel = NormalizeOptional(SpecModel),
        MaterialType = NormalizeOptional(MaterialType),
        SupplierId = SupplierId,
        RegisterNo = NormalizeOptional(RegisterNo),
        StorageCondition = NormalizeOptional(StorageCondition),
        ValidPeriod = NormalizeOptional(ValidPeriod),
        Remark = NormalizeOptional(Remark)
    };

    public UpdateConsumableRequest ToUpdateRequest()
    {
        var request = ToCreateRequest();
        return new UpdateConsumableRequest
        {
            HospitalId = request.HospitalId,
            MaterialName = request.MaterialName,
            Brand = request.Brand,
            SpecModel = request.SpecModel,
            MaterialType = request.MaterialType,
            SupplierId = request.SupplierId,
            RegisterNo = request.RegisterNo,
            StorageCondition = request.StorageCondition,
            ValidPeriod = request.ValidPeriod,
            Remark = request.Remark
        };
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}