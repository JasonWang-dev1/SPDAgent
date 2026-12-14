using Microsoft.EntityFrameworkCore;
using SPDAgentTest.Models.Entities;

namespace SPDAgentTest.Data;

/// <summary>SPD 数据库上下文。</summary>
public class SPDDbContext : DbContext
{
    public SPDDbContext(DbContextOptions<SPDDbContext> options)
        : base(options)
    {
    }

    public DbSet<Hospital> Hospitals => Set<Hospital>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<SpdMaterialMain> SpdMaterialMains => Set<SpdMaterialMain>();
    public DbSet<MaterialUdi> MaterialUdis => Set<MaterialUdi>();
    public DbSet<IcdDict> IcdDicts => Set<IcdDict>();
    public DbSet<DrgDipDict> DrgDipDicts => Set<DrgDipDict>();
    public DbSet<ClinicOperation> ClinicOperations => Set<ClinicOperation>();
    public DbSet<MaterialStock> MaterialStocks => Set<MaterialStock>();
    public DbSet<MaterialIoLog> MaterialIoLogs => Set<MaterialIoLog>();
    public DbSet<OcrRecLog> OcrRecLogs => Set<OcrRecLog>();
    public DbSet<PacsImage> PacsImages => Set<PacsImage>();
    public DbSet<PacsAiFeature> PacsAiFeatures => Set<PacsAiFeature>();
    public DbSet<ImgMaterialRule> ImgMaterialRules => Set<ImgMaterialRule>();
    public DbSet<ImgClinicEffect> ImgClinicEffects => Set<ImgClinicEffect>();
    public DbSet<StaffMaterialBehavior> StaffMaterialBehaviors => Set<StaffMaterialBehavior>();
    public DbSet<StaffAlertRecord> StaffAlertRecords => Set<StaffAlertRecord>();
    public DbSet<ClinicOutcome> ClinicOutcomes => Set<ClinicOutcome>();
    public DbSet<FinCost> FinCosts => Set<FinCost>();
    public DbSet<MaterialCommentRaw> MaterialCommentRaws => Set<MaterialCommentRaw>();
    public DbSet<MaterialCommentScore> MaterialCommentScores => Set<MaterialCommentScore>();
    public DbSet<SpdSupplyChain> SpdSupplyChains => Set<SpdSupplyChain>();
    public DbSet<KbIterLog> KbIterLogs => Set<KbIterLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Department>()
            .HasIndex(e => e.HospitalId)
            .HasDatabaseName("idx_hospital_id");

        modelBuilder.Entity<Staff>(entity =>
        {
            entity.HasIndex(e => e.DeptId).HasDatabaseName("idx_dept");
            entity.HasIndex(e => e.HospitalId).HasDatabaseName("idx_hospital");
        });

        modelBuilder.Entity<Supplier>()
            .HasIndex(e => e.HospitalId)
            .HasDatabaseName("idx_hospital");

        modelBuilder.Entity<SpdMaterialMain>(entity =>
        {
            entity.HasIndex(e => e.SupplierId).HasDatabaseName("idx_supplier");
            entity.HasIndex(e => e.HospitalId).HasDatabaseName("idx_hospital");
        });

        modelBuilder.Entity<MaterialUdi>(entity =>
        {
            entity.HasIndex(e => e.UdiCode).IsUnique().HasDatabaseName("uk_udi");
            entity.HasIndex(e => e.MaterialId).HasDatabaseName("idx_material");
        });

        modelBuilder.Entity<IcdDict>()
            .HasIndex(e => new { e.IcdType, e.IcdCode })
            .IsUnique()
            .HasDatabaseName("uk_icd");

        modelBuilder.Entity<DrgDipDict>()
            .HasIndex(e => e.DrgCode)
            .IsUnique()
            .HasDatabaseName("uk_drg");

        modelBuilder.Entity<ClinicOperation>()
            .HasIndex(e => e.OpIcdCode)
            .HasDatabaseName("idx_op_icd");

        modelBuilder.Entity<MaterialStock>(entity =>
        {
            entity.HasIndex(e => e.MaterialId).HasDatabaseName("idx_material");
            entity.HasIndex(e => e.UdiCode).HasDatabaseName("idx_udi");
        });

        modelBuilder.Entity<MaterialIoLog>(entity =>
        {
            entity.HasIndex(e => e.MaterialId).HasDatabaseName("idx_material");
            entity.HasIndex(e => e.UdiCode).HasDatabaseName("idx_udi");
            entity.HasIndex(e => e.RfidCode).HasDatabaseName("idx_rfid");
            entity.HasIndex(e => e.BizRefNo).HasDatabaseName("idx_biz_ref");
        });

        modelBuilder.Entity<OcrRecLog>(entity =>
        {
            entity.HasIndex(e => e.MaterialId).HasDatabaseName("idx_material");
            entity.HasIndex(e => e.UdiCode).HasDatabaseName("idx_udi");
        });

        modelBuilder.Entity<PacsImage>(entity =>
        {
            entity.HasIndex(e => e.StudyInstanceUid).IsUnique().HasDatabaseName("uk_study_uid");
            entity.HasIndex(e => e.PatientHashId).HasDatabaseName("idx_patient_hash");
        });

        modelBuilder.Entity<PacsAiFeature>(entity =>
        {
            entity.HasIndex(e => e.PacsImageId).HasDatabaseName("idx_pacs_img");
            entity.HasIndex(e => e.PatientHashId).HasDatabaseName("idx_patient_hash");
        });

        modelBuilder.Entity<ImgMaterialRule>()
            .HasIndex(e => e.OpIcdCode)
            .HasDatabaseName("idx_op_icd");

        modelBuilder.Entity<ImgClinicEffect>(entity =>
        {
            entity.HasIndex(e => e.PacsAiFeatureId).HasDatabaseName("idx_ai_feature");
            entity.HasIndex(e => e.MaterialId).HasDatabaseName("idx_material");
        });

        modelBuilder.Entity<StaffMaterialBehavior>(entity =>
        {
            entity.HasIndex(e => new { e.StaffId, e.StatDate, e.OpIcdCode, e.MaterialId })
                .IsUnique()
                .HasDatabaseName("uk_staff_stat");
            entity.HasIndex(e => e.StaffId).HasDatabaseName("idx_staff");
            entity.HasIndex(e => e.OpIcdCode).HasDatabaseName("idx_op_icd");
        });

        modelBuilder.Entity<StaffAlertRecord>()
            .HasIndex(e => e.StaffId)
            .HasDatabaseName("idx_staff");

        modelBuilder.Entity<ClinicOutcome>(entity =>
        {
            entity.HasIndex(e => e.PatientHashId).HasDatabaseName("idx_patient_hash");
            entity.HasIndex(e => e.OpIcdCode).HasDatabaseName("idx_op_icd");
        });

        modelBuilder.Entity<FinCost>(entity =>
        {
            entity.HasIndex(e => new { e.MaterialId, e.StatMonth })
                .IsUnique()
                .HasDatabaseName("uk_material_month");
            entity.HasIndex(e => e.MaterialId).HasDatabaseName("idx_material");
        });

        modelBuilder.Entity<MaterialCommentRaw>()
            .HasIndex(e => e.MaterialId)
            .HasDatabaseName("idx_material");

        modelBuilder.Entity<MaterialCommentScore>()
            .HasIndex(e => e.MaterialId)
            .HasDatabaseName("idx_material");

        modelBuilder.Entity<SpdSupplyChain>(entity =>
        {
            entity.HasIndex(e => new { e.MaterialId, e.StatMonth })
                .IsUnique()
                .HasDatabaseName("uk_material_stat");
            entity.HasIndex(e => e.MaterialId).HasDatabaseName("idx_material");
        });

        modelBuilder.Entity<KbIterLog>()
            .HasIndex(e => e.KbType)
            .HasDatabaseName("idx_kb_type");

        // 所有审计时间字段均交由 MySQL 默认值维护。
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            entityType.FindProperty("CreateTime")?.SetDefaultValueSql("CURRENT_TIMESTAMP");
            entityType.FindProperty("UpdateTime")?.SetDefaultValueSql("CURRENT_TIMESTAMP");
        }
    }
}



