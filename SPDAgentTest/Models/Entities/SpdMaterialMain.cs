using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>耗材基础主数据知识库。</summary>
[Table("spd_material_main")]
public class SpdMaterialMain
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [Required]
    [MaxLength(500)]
    [Column("material_name")]
    public string MaterialName { get; set; } = string.Empty;

    [MaxLength(100)]
    [Column("brand")]
    public string? Brand { get; set; }

    [MaxLength(200)]
    [Column("spec_model")]
    public string? SpecModel { get; set; }

    [MaxLength(100)]
    [Column("material_type")]
    public string? MaterialType { get; set; }

    [Column("supplier_id")]
    public long? SupplierId { get; set; }

    [MaxLength(128)]
    [Column("register_no")]
    public string? RegisterNo { get; set; }

    [MaxLength(500)]
    [Column("storage_condition")]
    public string? StorageCondition { get; set; }

    [MaxLength(64)]
    [Column("valid_period")]
    public string? ValidPeriod { get; set; }

    [Column("material_text", TypeName = "text")]
    public string? MaterialText { get; set; }

    [Column("indications", TypeName = "text")]
    public string? Indications { get; set; }

    [Column("contraindications", TypeName = "text")]
    public string? Contraindications { get; set; }

    [Column("remark", TypeName = "text")]
    public string? Remark { get; set; }

    [Column("is_deleted")]
    public bool IsDeleted { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }

    [Column("update_time", TypeName = "datetime")]
    public DateTime? UpdateTime { get; set; }
}


