using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>ICD 疾病和手术操作编码字典。</summary>
[Table("spd_icd_dict")]
public class IcdDict
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(32)]
    [Column("icd_type")]
    public string IcdType { get; set; } = string.Empty;

    [Required]
    [MaxLength(64)]
    [Column("icd_code")]
    public string IcdCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    [Column("icd_name")]
    public string IcdName { get; set; } = string.Empty;

    [MaxLength(64)]
    [Column("parent_code")]
    public string? ParentCode { get; set; }

    [Column("remark", TypeName = "text")]
    public string? Remark { get; set; }

    [Column("is_deleted")]
    public bool IsDeleted { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }
}

