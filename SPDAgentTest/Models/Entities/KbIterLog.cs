using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>知识库迭代更新日志。</summary>
[Table("spd_kb_iter_log")]
public class KbIterLog
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [Required]
    [MaxLength(100)]
    [Column("kb_type")]
    public string KbType { get; set; } = string.Empty;

    [Required]
    [MaxLength(64)]
    [Column("iter_version")]
    public string IterVersion { get; set; } = string.Empty;

    [Column("iter_content", TypeName = "text")]
    public string? IterContent { get; set; }

    [Column("sample_increase")]
    public int SampleIncrease { get; set; }

    [Column("operator_staff_id")]
    public long? OperatorStaffId { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }
}

