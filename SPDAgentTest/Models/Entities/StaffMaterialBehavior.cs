using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>医护人员耗材行为知识库。</summary>
[Table("spd_staff_material_behavior")]
public class StaffMaterialBehavior
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [Column("staff_id")]
    public long StaffId { get; set; }

    [Column("stat_date", TypeName = "date")]
    public DateOnly StatDate { get; set; }

    [MaxLength(64)]
    [Column("op_icd_code")]
    public string? OpIcdCode { get; set; }

    [Column("material_id")]
    public long MaterialId { get; set; }

    [Column("use_total_num", TypeName = "decimal(16,4)")]
    public decimal UseTotalNum { get; set; }

    [Column("same_type_total_num", TypeName = "decimal(16,4)")]
    public decimal SameTypeTotalNum { get; set; }

    [Column("brand_ratio", TypeName = "decimal(10,4)")]
    public decimal? BrandRatio { get; set; }

    [Column("dept_avg_ratio", TypeName = "decimal(10,4)")]
    public decimal? DeptAvgRatio { get; set; }

    [Column("hospital_avg_ratio", TypeName = "decimal(10,4)")]
    public decimal? HospitalAvgRatio { get; set; }

    [Column("z_score", TypeName = "decimal(12,4)")]
    public decimal? ZScore { get; set; }

    [Column("return_rate", TypeName = "decimal(10,4)")]
    public decimal? ReturnRate { get; set; }

    [Column("loss_rate", TypeName = "decimal(10,4)")]
    public decimal? LossRate { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }
}

