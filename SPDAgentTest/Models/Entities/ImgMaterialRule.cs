using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>医学影像与耗材适配规则知识库。</summary>
[Table("spd_img_material_rule")]
public class ImgMaterialRule
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [MaxLength(64)]
    [Column("op_icd_code")]
    public string? OpIcdCode { get; set; }

    [MaxLength(200)]
    [Column("lesion_type")]
    public string? LesionType { get; set; }

    [Required]
    [Column("feature_threshold_json", TypeName = "text")]
    public string FeatureThresholdJson { get; set; } = string.Empty;

    [Required]
    [Column("material_spec_range_json", TypeName = "text")]
    public string MaterialSpecRangeJson { get; set; } = string.Empty;

    [Column("forbid_material_ids", TypeName = "text")]
    public string? ForbidMaterialIds { get; set; }

    [MaxLength(200)]
    [Column("template_name")]
    public string? TemplateName { get; set; }

    [Column("baseline_desc", TypeName = "text")]
    public string? BaselineDesc { get; set; }

    [MaxLength(32)]
    [Column("version")]
    public string? Version { get; set; }

    [Column("is_effective")]
    public bool IsEffective { get; set; } = true;

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }

    [Column("update_time", TypeName = "datetime")]
    public DateTime? UpdateTime { get; set; }
}


