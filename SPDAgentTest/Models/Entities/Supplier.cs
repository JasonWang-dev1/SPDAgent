using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>供应商及生产厂商。</summary>
[Table("spd_supplier")]
public class Supplier
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("supplier_name")]
    public string SupplierName { get; set; } = string.Empty;

    [MaxLength(64)]
    [Column("supplier_code")]
    public string? SupplierCode { get; set; }

    [MaxLength(200)]
    [Column("manufacturer")]
    public string? Manufacturer { get; set; }

    [MaxLength(64)]
    [Column("contact_person")]
    public string? ContactPerson { get; set; }

    [MaxLength(32)]
    [Column("phone")]
    public string? Phone { get; set; }

    [Column("is_deleted")]
    public bool IsDeleted { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }

    [Column("update_time", TypeName = "datetime")]
    public DateTime? UpdateTime { get; set; }
}

