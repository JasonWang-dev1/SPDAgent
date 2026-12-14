using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>医护人员信息。</summary>
[Table("spd_staff")]
public class Staff
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [Column("dept_id")]
    public long DeptId { get; set; }

    [Required]
    [MaxLength(64)]
    [Column("staff_name")]
    public string StaffName { get; set; } = string.Empty;

    [MaxLength(64)]
    [Column("staff_no")]
    public string? StaffNo { get; set; }

    [MaxLength(64)]
    [Column("title")]
    public string? Title { get; set; }

    [MaxLength(32)]
    [Column("staff_type")]
    public string? StaffType { get; set; }

    [MaxLength(100)]
    [Column("specialty")]
    public string? Specialty { get; set; }

    [Column("is_deleted")]
    public bool IsDeleted { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }

    [Column("update_time", TypeName = "datetime")]
    public DateTime? UpdateTime { get; set; }
}

