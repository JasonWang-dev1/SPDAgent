using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>耗材出入库、领用、退回和损耗日志。</summary>
[Table("spd_material_io_log")]
public class MaterialIoLog
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [Column("material_id")]
    public long MaterialId { get; set; }

    [MaxLength(256)]
    [Column("udi_code")]
    public string? UdiCode { get; set; }

    [Required]
    [MaxLength(32)]
    [Column("io_type")]
    public string IoType { get; set; } = string.Empty;

    [Column("io_num", TypeName = "decimal(16,4)")]
    public decimal IoNum { get; set; }

    [Column("stock_after", TypeName = "decimal(16,4)")]
    public decimal? StockAfter { get; set; }

    [Column("operator_staff_id")]
    public long? OperatorStaffId { get; set; }

    [MaxLength(128)]
    [Column("rfid_code")]
    public string? RfidCode { get; set; }

    [MaxLength(128)]
    [Column("biz_ref_no")]
    public string? BizRefNo { get; set; }

    [Column("remark", TypeName = "text")]
    public string? Remark { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }
}

