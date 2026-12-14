using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>UDI、医保和集采编码映射。</summary>
[Table("spd_material_udi")]
public class MaterialUdi
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("material_id")]
    public long MaterialId { get; set; }

    [Required]
    [MaxLength(256)]
    [Column("udi_code")]
    public string UdiCode { get; set; } = string.Empty;

    [MaxLength(128)]
    [Column("medical_insurance_code")]
    public string? MedicalInsuranceCode { get; set; }

    [MaxLength(64)]
    [Column("drg_code")]
    public string? DrgCode { get; set; }

    [Column("purchase_price", TypeName = "decimal(12,4)")]
    public decimal? PurchasePrice { get; set; }

    [Column("settle_price", TypeName = "decimal(12,4)")]
    public decimal? SettlePrice { get; set; }

    [Column("volume_buy_price", TypeName = "decimal(12,4)")]
    public decimal? VolumeBuyPrice { get; set; }

    [Column("is_deleted")]
    public bool IsDeleted { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }

    [Column("update_time", TypeName = "datetime")]
    public DateTime? UpdateTime { get; set; }
}

