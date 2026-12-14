using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>科室信息。</summary>
[Table("spd_department")]
public class Department
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [Required]
    [MaxLength(100)]
    [Column("dept_name")]
    public string DeptName { get; set; } = string.Empty;

    [MaxLength(64)]
    [Column("dept_code")]
    public string? DeptCode { get; set; }

    [MaxLength(64)]
    [Column("dept_type")]
    public string? DeptType { get; set; }

    [Column("parent_id")]
    public long? ParentId { get; set; }

    [Column("is_deleted")]
    public bool IsDeleted { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }

    [Column("update_time", TypeName = "datetime")]
    public DateTime? UpdateTime { get; set; }
}

