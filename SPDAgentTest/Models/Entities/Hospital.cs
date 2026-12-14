using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>医院主体。</summary>
[Table("spd_hospital")]
public class Hospital
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("hospital_name")]
    public string HospitalName { get; set; } = string.Empty;

    [MaxLength(64)]
    [Column("hospital_code")]
    public string? HospitalCode { get; set; }

    [Required]
    [MaxLength(64)]
    [Column("tenant_id")]
    public string TenantId { get; set; } = string.Empty;

    [MaxLength(500)]
    [Column("contact_info")]
    public string? ContactInfo { get; set; }

    [Column("is_deleted")]
    public bool IsDeleted { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }

    [Column("update_time", TypeName = "datetime")]
    public DateTime? UpdateTime { get; set; }
}

