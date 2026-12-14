using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>PACS 脱敏影像元数据。</summary>
[Table("spd_pacs_image")]
public class PacsImage
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [Required]
    [MaxLength(256)]
    [Column("study_instance_uid")]
    public string StudyInstanceUid { get; set; } = string.Empty;

    [MaxLength(256)]
    [Column("series_instance_uid")]
    public string? SeriesInstanceUid { get; set; }

    [MaxLength(32)]
    [Column("modality")]
    public string? Modality { get; set; }

    [MaxLength(100)]
    [Column("body_part")]
    public string? BodyPart { get; set; }

    [Column("lesion_desc", TypeName = "text")]
    public string? LesionDesc { get; set; }

    [MaxLength(500)]
    [Column("image_store_path")]
    public string? ImageStorePath { get; set; }

    [Column("exam_time", TypeName = "datetime")]
    public DateTime? ExamTime { get; set; }

    [Column("dept_id")]
    public long? DeptId { get; set; }

    [Required]
    [MaxLength(128)]
    [Column("patient_hash_id")]
    public string PatientHashId { get; set; } = string.Empty;

    [Column("is_invalid")]
    public bool IsInvalid { get; set; }

    [Column("is_deleted")]
    public bool IsDeleted { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }
}

