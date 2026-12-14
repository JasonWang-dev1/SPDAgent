using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>医师耗材异常预警记录。</summary>
[Table("spd_staff_alert_record")]
public class StaffAlertRecord
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [Column("staff_id")]
    public long StaffId { get; set; }

    [Required]
    [MaxLength(64)]
    [Column("alert_type")]
    public string AlertType { get; set; } = string.Empty;

    [Column("alert_content", TypeName = "text")]
    public string? AlertContent { get; set; }

    [Column("alert_value_json", TypeName = "text")]
    public string? AlertValueJson { get; set; }

    [Column("alert_level")]
    public byte? AlertLevel { get; set; }

    [Column("handle_status")]
    public byte HandleStatus { get; set; }

    [Column("handle_user_id")]
    public long? HandleUserId { get; set; }

    [Column("handle_note", TypeName = "text")]
    public string? HandleNote { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }

    [Column("update_time", TypeName = "datetime")]
    public DateTime? UpdateTime { get; set; }
}

