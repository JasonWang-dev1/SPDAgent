using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>医护、患者和物流人员的原始评价文本。</summary>
[Table("spd_material_comment_raw")]
public class MaterialCommentRaw
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [Column("material_id")]
    public long MaterialId { get; set; }

    [Required]
    [MaxLength(32)]
    [Column("comment_role")]
    public string CommentRole { get; set; } = string.Empty;

    [Required]
    [Column("raw_text", TypeName = "text")]
    public string RawText { get; set; } = string.Empty;

    [MaxLength(64)]
    [Column("source_biz")]
    public string? SourceBiz { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }
}

