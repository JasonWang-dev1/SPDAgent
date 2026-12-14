using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>DRG/DIP 病种字典。</summary>
[Table("spd_drg_dip_dict")]
public class DrgDipDict
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(64)]
    [Column("drg_code")]
    public string DrgCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(300)]
    [Column("drg_name")]
    public string DrgName { get; set; } = string.Empty;

    [Column("control_rule", TypeName = "text")]
    public string? ControlRule { get; set; }

    [Column("is_deleted")]
    public bool IsDeleted { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }
}

