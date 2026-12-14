using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>SPD 院内供应链运营知识库。</summary>
[Table("spd_spd_supply_chain")]
public class SpdSupplyChain
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [Column("material_id")]
    public long MaterialId { get; set; }

    [Column("turn_over_days", TypeName = "decimal(10,2)")]
    public decimal? TurnOverDays { get; set; }

    [Column("scrap_count", TypeName = "decimal(16,4)")]
    public decimal ScrapCount { get; set; }

    [Column("scrap_cost", TypeName = "decimal(14,4)")]
    public decimal? ScrapCost { get; set; }

    [Column("delivery_delay_count")]
    public int DeliveryDelayCount { get; set; }

    [MaxLength(64)]
    [Column("sop_version")]
    public string? SopVersion { get; set; }

    [Column("stat_month", TypeName = "date")]
    public DateOnly StatMonth { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }
}

