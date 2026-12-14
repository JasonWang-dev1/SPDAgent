using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>临床结局疗效知识库。</summary>
[Table("spd_clinic_outcome")]
public class ClinicOutcome
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [Required]
    [MaxLength(128)]
    [Column("patient_hash_id")]
    public string PatientHashId { get; set; } = string.Empty;

    [MaxLength(64)]
    [Column("op_icd_code")]
    public string? OpIcdCode { get; set; }

    [Column("material_ids", TypeName = "text")]
    public string? MaterialIds { get; set; }

    [Column("inhospital_days")]
    public int? InhospitalDays { get; set; }

    [Column("complication")]
    public bool? Complication { get; set; }

    [Column("recurrence")]
    public bool? Recurrence { get; set; }

    [Column("re_operation")]
    public bool? ReOperation { get; set; }

    [Column("complaint_flag")]
    public bool? ComplaintFlag { get; set; }

    [Column("follow_text", TypeName = "text")]
    public string? FollowText { get; set; }

    [Column("follow_time", TypeName = "datetime")]
    public DateTime? FollowTime { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }
}

