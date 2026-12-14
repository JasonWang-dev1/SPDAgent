using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>科室二级库或智能柜耗材库存。</summary>
[Table("spd_material_stock")]
public class MaterialStock
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [Column("dept_id")]
    public long? DeptId { get; set; }

    [Column("material_id")]
    public long MaterialId { get; set; }

    [MaxLength(256)]
    [Column("udi_code")]
    public string? UdiCode { get; set; }

    [Column("stock_num", TypeName = "decimal(16,4)")]
    public decimal StockNum { get; set; }

    [MaxLength(200)]
    [Column("storage_loc")]
    public string? StorageLoc { get; set; }

    [Column("expire_date", TypeName = "date")]
    public DateOnly? ExpireDate { get; set; }

    [Column("is_deleted")]
    public bool IsDeleted { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }

    [Column("update_time", TypeName = "datetime")]
    public DateTime? UpdateTime { get; set; }
}

