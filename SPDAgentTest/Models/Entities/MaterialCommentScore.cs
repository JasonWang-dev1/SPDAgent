using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>NLP 处理后的耗材量化评分。</summary>
[Table("spd_material_comment_score")]
public class MaterialCommentScore
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [Column("material_id")]
    public long MaterialId { get; set; }

    [Column("raw_comment_id")]
    public long? RawCommentId { get; set; }

    [Column("quality_score", TypeName = "decimal(5,2)")]
    public decimal? QualityScore { get; set; }

    [Column("curative_score", TypeName = "decimal(5,2)")]
    public decimal? CurativeScore { get; set; }

    [Column("storage_score", TypeName = "decimal(5,2)")]
    public decimal? StorageScore { get; set; }

    [Column("cost_perf_score", TypeName = "decimal(5,2)")]
    public decimal? CostPerfScore { get; set; }

    [MaxLength(32)]
    [Column("sentiment_label")]
    public string? SentimentLabel { get; set; }

    [Column("tag_json", TypeName = "text")]
    public string? TagJson { get; set; }

    [MaxLength(64)]
    [Column("model_version")]
    public string? ModelVersion { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }
}

