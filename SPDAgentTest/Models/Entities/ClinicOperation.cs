using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>临床诊疗术式与耗材匹配知识库。</summary>
[Table("spd_clinic_operation")]
public class ClinicOperation
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [Required]
    [MaxLength(64)]
    [Column("op_icd_code")]
    public string OpIcdCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(300)]
    [Column("op_name")]
    public string OpName { get; set; } = string.Empty;

    [Column("clinical_path", TypeName = "text")]
    public string? ClinicalPath { get; set; }

    [Column("spec_kit_json", TypeName = "text")]
    public string? SpecKitJson { get; set; }

    [Column("guide_content", TypeName = "text")]
    public string? GuideContent { get; set; }

    [Column("is_deleted")]
    public bool IsDeleted { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }

    [Column("update_time", TypeName = "datetime")]
    public DateTime? UpdateTime { get; set; }
}

