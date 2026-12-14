using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>PACS AI 解析的病灶及解剖量化特征。</summary>
[Table("spd_pacs_ai_feature")]
public class PacsAiFeature
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("pacs_image_id")]
    public long PacsImageId { get; set; }

    [Required]
    [MaxLength(128)]
    [Column("patient_hash_id")]
    public string PatientHashId { get; set; } = string.Empty;

    [Column("lesion_size_json", TypeName = "text")]
    public string? LesionSizeJson { get; set; }

    [Column("anat_param_json", TypeName = "text")]
    public string? AnatParamJson { get; set; }

    [MaxLength(200)]
    [Column("lesion_type")]
    public string? LesionType { get; set; }

    [MaxLength(64)]
    [Column("ai_model_version")]
    public string? AiModelVersion { get; set; }

    [Column("ai_report", TypeName = "text")]
    public string? AiReport { get; set; }

    [Column("doctor_review")]
    public bool DoctorReview { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }
}

