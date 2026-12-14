using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SPDAgentTest.Models.Entities;

/// <summary>财务及资金成本知识库。</summary>
[Table("spd_fin_cost")]
public class FinCost
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Column("hospital_id")]
    public long HospitalId { get; set; }

    [Column("material_id")]
    public long MaterialId { get; set; }

    [Column("stat_month", TypeName = "date")]
    public DateOnly StatMonth { get; set; }

    [Column("purchase_price", TypeName = "decimal(12,4)")]
    public decimal? PurchasePrice { get; set; }

    [Column("settle_price", TypeName = "decimal(12,4)")]
    public decimal? SettlePrice { get; set; }

    [Column("stock_occupy_cost", TypeName = "decimal(14,4)")]
    public decimal? StockOccupyCost { get; set; }

    [Column("storage_cost", TypeName = "decimal(14,4)")]
    public decimal? StorageCost { get; set; }

    [Column("logistics_cost", TypeName = "decimal(14,4)")]
    public decimal? LogisticsCost { get; set; }

    [Column("loss_cost", TypeName = "decimal(14,4)")]
    public decimal? LossCost { get; set; }

    [Column("drg_cost_json", TypeName = "text")]
    public string? DrgCostJson { get; set; }

    [Column("cash_occupy", TypeName = "decimal(14,4)")]
    public decimal? CashOccupy { get; set; }

    [Column("create_time", TypeName = "datetime")]
    public DateTime CreateTime { get; set; }
}

