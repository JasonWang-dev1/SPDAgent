using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>OCR 耗材包装识别采集日志。</summary>
[Table("spd_ocr_rec_log")]
public class OcrRecLog
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [MaxLength(500)]
    [Column("pic_url")]
    public string? PicUrl { get; set; }

    [Column("ocr_raw_text", TypeName = "text")]
    public string? OcrRawText { get; set; }

    [Column("parse_json", TypeName = "text")]
    public string? ParseJson { get; set; }

    [Column("material_id")]
    public long? MaterialId { get; set; }

    [MaxLength(256)]
    [Column("udi_code")]
    public string? UdiCode { get; set; }

    [Column("review_status")]
    public byte ReviewStatus { get; set; }

    [Column("review_staff_id")]
    public long? ReviewStaffId { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }
}

