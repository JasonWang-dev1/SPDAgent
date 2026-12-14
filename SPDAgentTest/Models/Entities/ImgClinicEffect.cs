using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>影像临床效果关联知识库。</summary>
[Table("spd_img_clinic_effect")]
public class ImgClinicEffect
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("pacs_ai_feature_id")]
    public long PacsAiFeatureId { get; set; }

    [Column("material_id")]
    public long MaterialId { get; set; }

    [Column("complication_rate", TypeName = "decimal(8,4)")]
    public decimal? ComplicationRate { get; set; }

    [Column("recurrence_rate", TypeName = "decimal(8,4)")]
    public decimal? RecurrenceRate { get; set; }

    [Column("success_rate", TypeName = "decimal(8,4)")]
    public decimal? SuccessRate { get; set; }

    [Column("re_operation")]
    public bool? ReOperation { get; set; }

    [Column("patient_complaint")]
    public bool? PatientComplaint { get; set; }

    [Column("follow_content", TypeName = "text")]
    public string? FollowContent { get; set; }

    [Column("stat_sample_count")]
    public int StatSampleCount { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }
}

