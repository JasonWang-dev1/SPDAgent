using Microsoft.EntityFrameworkCore;
using SPDAgentTest.Data;
using SPDAgentTest.Models.Entities;

namespace SPDAgentTest.Services;

/// <summary>
/// 仅用于 Development 环境的幂等演示数据初始化器。
/// 当基础业务表为空时，在一个事务内建立院区、科室、供应商、耗材、库存、成本、供应链和出入库数据。
/// 已有业务数据时直接跳过，绝不覆盖或追加现有档案。
/// </summary>
public sealed class DemoDataSeeder
{
    private const string MainHospitalCode = "DEMO-HOSP-001";
    private const string EastHospitalCode = "DEMO-HOSP-002";
    private const string DemoTenantId = "demo-tenant";
    private const string IoRefPrefix = "DEMO-IO-";

    private readonly SPDDbContext _db;
    private readonly ILogger<DemoDataSeeder> _logger;

    public DemoDataSeeder(SPDDbContext db, ILogger<DemoDataSeeder> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<bool> SeedAsync(CancellationToken cancellationToken = default)
    {
        var existing = await ReadBaseCountsAsync(cancellationToken);
        if (existing.Total > 0)
        {
            _logger.LogInformation(
                "检测到已有基础数据（院区 {Hospitals}、科室 {Departments}、供应商 {Suppliers}、耗材 {Materials}），跳过演示数据初始化。",
                existing.Hospitals,
                existing.Departments,
                existing.Suppliers,
                existing.Materials);
            return false;
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            // 事务内二次检查，避免并发启动时重复写入。
            existing = await ReadBaseCountsAsync(cancellationToken);
            if (existing.Total > 0)
            {
                _logger.LogInformation("演示数据初始化检测到并发写入，本次跳过。");
                return false;
            }

            var summary = await SeedCoreAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            _logger.LogInformation(
                "演示数据初始化完成：院区 {Hospitals}、科室 {Departments}、医护人员 {Staff}、供应商 {Suppliers}、耗材 {Materials}、库存批次 {Stocks}、出入库日志 {IoLogs}。",
                summary.Hospitals,
                summary.Departments,
                summary.Staff,
                summary.Suppliers,
                summary.Materials,
                summary.Stocks,
                summary.IoLogs);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private async Task<BaseCounts> ReadBaseCountsAsync(CancellationToken cancellationToken)
    {
        var hospitals = await _db.Hospitals.CountAsync(cancellationToken);
        var departments = await _db.Departments.CountAsync(cancellationToken);
        var suppliers = await _db.Suppliers.CountAsync(cancellationToken);
        var materials = await _db.SpdMaterialMains.CountAsync(cancellationToken);
        return new BaseCounts(hospitals, departments, suppliers, materials);
    }

    private async Task<SeedSummary> SeedCoreAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);
        var statMonth = new DateOnly(today.Year, today.Month, 1);

        var hospitalsByCode = await SeedHospitalsAsync(now, cancellationToken);
        var departmentsByKey = await SeedDepartmentsAsync(now, cancellationToken);
        var staffByKey = await SeedStaffAsync(now, cancellationToken);
        var suppliersByKey = await SeedSuppliersAsync(now, cancellationToken);
        var materialSeeds = BuildMaterialSeeds();
        var materialPairs = new List<(MaterialSeed Seed, SpdMaterialMain Material)>(materialSeeds.Count);

        foreach (var seed in materialSeeds)
        {
            var hospital = hospitalsByCode[seed.HospitalCode];
            var supplier = suppliersByKey[(seed.HospitalCode, seed.SupplierCode)];
            var suffix = seed.UdiCode["DEMO-UDI-".Length..];
            var material = new SpdMaterialMain
            {
                HospitalId = hospital.Id,
                MaterialName = seed.Name,
                Brand = seed.Brand,
                SpecModel = seed.SpecModel,
                MaterialType = seed.Category,
                SupplierId = supplier.Id,
                RegisterNo = $"DEMO-REG-{suffix}",
                StorageCondition = StorageConditionFor(seed.Category),
                ValidPeriod = ValidPeriodFor(seed.Category),
                MaterialText = $"【演示数据】{seed.Name}，规格 {seed.SpecModel}。",
                Indications = "仅用于本地开发与界面联动验证，不代表真实医疗器械说明。",
                Contraindications = "演示数据，不用于临床决策。",
                Remark = "DEMO 演示耗材；仅可在开发环境使用。",
                IsDeleted = false,
                CreateTime = now,
                UpdateTime = now
            };
            _db.SpdMaterialMains.Add(material);
            materialPairs.Add((seed, material));
        }

        await _db.SaveChangesAsync(cancellationToken);

        var existingUdiCodes = (await _db.MaterialUdis
            .AsNoTracking()
            .Select(item => item.UdiCode)
            .ToListAsync(cancellationToken))
            .ToHashSet();
        var existingIoRefs = (await _db.MaterialIoLogs
            .AsNoTracking()
            .Where(item => item.BizRefNo != null && item.BizRefNo.StartsWith(IoRefPrefix))
            .Select(item => item.BizRefNo!)
            .ToListAsync(cancellationToken))
            .ToHashSet();

        var stockCount = 0;
        var ioLogCount = 0;

        for (var index = 0; index < materialPairs.Count; index++)
        {
            var (seed, material) = materialPairs[index];
            var hospital = hospitalsByCode[seed.HospitalCode];
            var supplier = suppliersByKey[(seed.HospitalCode, seed.SupplierCode)];

            if (existingUdiCodes.Add(seed.UdiCode))
            {
                _db.MaterialUdis.Add(new MaterialUdi
                {
                    MaterialId = material.Id,
                    UdiCode = seed.UdiCode,
                    MedicalInsuranceCode = seed.InsuranceCode,
                    DrgCode = $"DEMO-DRG-{seed.UdiCode["DEMO-UDI-".Length..]}",
                    PurchasePrice = Math.Round(seed.Price * 0.92m, 4),
                    SettlePrice = seed.Price,
                    VolumeBuyPrice = Math.Round(seed.Price * 0.88m, 4),
                    IsDeleted = false,
                    CreateTime = now,
                    UpdateTime = now
                });
            }

            _db.FinCosts.Add(new FinCost
            {
                HospitalId = hospital.Id,
                MaterialId = material.Id,
                StatMonth = statMonth,
                PurchasePrice = Math.Round(seed.Price * 0.92m, 4),
                SettlePrice = seed.Price,
                StockOccupyCost = Math.Round(seed.Price * seed.StockQuantity, 4),
                StorageCost = Math.Round(seed.Price * seed.StockQuantity * 0.015m, 4),
                LogisticsCost = Math.Round(seed.Price * seed.StockQuantity * 0.01m, 4),
                LossCost = 0,
                CashOccupy = Math.Round(seed.Price * seed.StockQuantity, 4),
                CreateTime = now
            });

            _db.SpdSupplyChains.Add(new SpdSupplyChain
            {
                HospitalId = hospital.Id,
                MaterialId = material.Id,
                TurnOverDays = seed.TurnOverDays,
                ScrapCount = 0,
                ScrapCost = 0,
                DeliveryDelayCount = seed.DeliveryDelayCount,
                SopVersion = "DEMO-SOP-1.0",
                StatMonth = statMonth,
                CreateTime = now
            });

            stockCount += AddStockBatches(
                seed,
                material,
                hospital.Id,
                departmentsByKey,
                today,
                now,
                index);

            var ioEvents = BuildIoEvents(seed, material.Id, now);
            var runningStock = 0m;
            for (var eventIndex = 0; eventIndex < ioEvents.Count; eventIndex++)
            {
                var ioEvent = ioEvents[eventIndex];
                runningStock += ioEvent.Quantity;
                var bizRefNo = $"{IoRefPrefix}{material.Id:D6}-{eventIndex:D2}";
                if (!existingIoRefs.Add(bizRefNo))
                {
                    continue;
                }

                var operatorStaff = staffByKey.GetValueOrDefault(
                    (seed.HospitalCode, seed.PrimaryDeptCode));
                _db.MaterialIoLogs.Add(new MaterialIoLog
                {
                    HospitalId = hospital.Id,
                    MaterialId = material.Id,
                    UdiCode = seed.UdiCode,
                    IoType = ioEvent.IoType,
                    IoNum = ioEvent.Quantity,
                    StockAfter = Math.Max(0, runningStock),
                    OperatorStaffId = operatorStaff?.Id,
                    RfidCode = null,
                    BizRefNo = bizRefNo,
                    Remark = "DEMO 演示出入库记录，仅用于开发环境数据联动验证。",
                    CreateTime = ioEvent.At
                });
                ioLogCount++;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new SeedSummary(
            Hospitals: hospitalsByCode.Count,
            Departments: departmentsByKey.Count,
            Staff: staffByKey.Count,
            Suppliers: suppliersByKey.Count,
            Materials: materialPairs.Count,
            Stocks: stockCount,
            IoLogs: ioLogCount);
    }

    private async Task<Dictionary<string, Hospital>> SeedHospitalsAsync(
        DateTime now,
        CancellationToken cancellationToken)
    {
        var seeds = new[]
        {
            new HospitalSeed(MainHospitalCode, "SPD 示范中心医院（本部）", "000-10000001（演示）"),
            new HospitalSeed(EastHospitalCode, "SPD 示范中心医院（东院区）", "000-10000002（演示）")
        };

        var entities = seeds.Select(seed => new Hospital
        {
            HospitalName = seed.Name,
            HospitalCode = seed.Code,
            TenantId = DemoTenantId,
            ContactInfo = seed.ContactInfo,
            IsDeleted = false,
            CreateTime = now,
            UpdateTime = now
        }).ToList();

        _db.Hospitals.AddRange(entities);
        await _db.SaveChangesAsync(cancellationToken);
        return entities.ToDictionary(item => item.HospitalCode!);
    }

    private async Task<Dictionary<(string HospitalCode, string DeptCode), Department>> SeedDepartmentsAsync(
        DateTime now,
        CancellationToken cancellationToken)
    {
        var hospitalIds = await _db.Hospitals
            .AsNoTracking()
            .Where(item => item.HospitalCode == MainHospitalCode || item.HospitalCode == EastHospitalCode)
            .ToDictionaryAsync(item => item.HospitalCode!, item => item.Id, cancellationToken);

        var seeds = new[]
        {
            new DepartmentSeed(MainHospitalCode, "DEMO-DEPT-OR", "手术室", "临床科室"),
            new DepartmentSeed(MainHospitalCode, "DEMO-DEPT-CARD", "心血管内科", "临床科室"),
            new DepartmentSeed(MainHospitalCode, "DEMO-DEPT-LAB", "检验科", "医技科室"),
            new DepartmentSeed(MainHospitalCode, "DEMO-DEPT-CSSD", "消毒供应中心", "医技科室"),
            new DepartmentSeed(EastHospitalCode, "DEMO-DEPT-SURG", "综合外科", "临床科室"),
            new DepartmentSeed(EastHospitalCode, "DEMO-DEPT-LAB", "东院检验科", "医技科室"),
            new DepartmentSeed(EastHospitalCode, "DEMO-DEPT-CSSD", "东院消毒供应中心", "医技科室")
        };

        var entities = seeds.Select(seed => new Department
        {
            HospitalId = hospitalIds[seed.HospitalCode],
            DeptName = seed.Name,
            DeptCode = seed.Code,
            DeptType = seed.Type,
            ParentId = null,
            IsDeleted = false,
            CreateTime = now,
            UpdateTime = now
        }).ToList();

        _db.Departments.AddRange(entities);
        await _db.SaveChangesAsync(cancellationToken);

        var result = new Dictionary<(string, string), Department>();
        for (var index = 0; index < seeds.Length; index++)
        {
            result[(seeds[index].HospitalCode, seeds[index].Code)] = entities[index];
        }

        return result;
    }

    private async Task<Dictionary<(string HospitalCode, string DeptCode), Staff>> SeedStaffAsync(
        DateTime now,
        CancellationToken cancellationToken)
    {
        var departments = await _db.Departments
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var departmentByKey = departments.ToDictionary(
            item => (HospitalCode: item.HospitalId, item.DeptCode),
            item => item.Id);
        var hospitalIds = await _db.Hospitals
            .AsNoTracking()
            .Where(item => item.HospitalCode == MainHospitalCode || item.HospitalCode == EastHospitalCode)
            .ToDictionaryAsync(item => item.HospitalCode!, item => item.Id, cancellationToken);

        var seeds = new[]
        {
            new StaffSeed(MainHospitalCode, "DEMO-DEPT-OR", "DEMO-STAFF-001", "张演示", "主管护师"),
            new StaffSeed(MainHospitalCode, "DEMO-DEPT-CARD", "DEMO-STAFF-002", "李演示", "护师"),
            new StaffSeed(MainHospitalCode, "DEMO-DEPT-LAB", "DEMO-STAFF-003", "王演示", "主管技师"),
            new StaffSeed(MainHospitalCode, "DEMO-DEPT-CSSD", "DEMO-STAFF-004", "赵演示", "消毒员"),
            new StaffSeed(EastHospitalCode, "DEMO-DEPT-SURG", "DEMO-STAFF-005", "周演示", "主管护师"),
            new StaffSeed(EastHospitalCode, "DEMO-DEPT-LAB", "DEMO-STAFF-006", "吴演示", "技师"),
            new StaffSeed(EastHospitalCode, "DEMO-DEPT-CSSD", "DEMO-STAFF-007", "郑演示", "消毒员")
        };

        var entities = seeds.Select(seed => new Staff
        {
            HospitalId = hospitalIds[seed.HospitalCode],
            DeptId = departmentByKey[(hospitalIds[seed.HospitalCode], seed.DeptCode)],
            StaffName = seed.Name,
            StaffNo = seed.StaffNo,
            Title = seed.Title,
            StaffType = "护理/医技（演示）",
            Specialty = "SPD 耗材运营",
            IsDeleted = false,
            CreateTime = now,
            UpdateTime = now
        }).ToList();

        _db.Staff.AddRange(entities);
        await _db.SaveChangesAsync(cancellationToken);

        var result = new Dictionary<(string, string), Staff>();
        for (var index = 0; index < seeds.Length; index++)
        {
            result[(seeds[index].HospitalCode, seeds[index].DeptCode)] = entities[index];
        }

        return result;
    }

    private async Task<Dictionary<(string HospitalCode, string SupplierCode), Supplier>> SeedSuppliersAsync(
        DateTime now,
        CancellationToken cancellationToken)
    {
        var hospitalIds = await _db.Hospitals
            .AsNoTracking()
            .Where(item => item.HospitalCode == MainHospitalCode || item.HospitalCode == EastHospitalCode)
            .ToDictionaryAsync(item => item.HospitalCode!, item => item.Id, cancellationToken);

        var seeds = new[]
        {
            new SupplierSeed(MainHospitalCode, "DEMO-SUP-001", "华东医械供应链（演示）", "苏州恒瑞医疗器械有限公司（演示）"),
            new SupplierSeed(MainHospitalCode, "DEMO-SUP-002", "安泰医疗用品（演示）", "河南安泰卫材有限公司（演示）"),
            new SupplierSeed(MainHospitalCode, "DEMO-SUP-003", "博康检验科技（演示）", "深圳博康诊断科技有限公司（演示）"),
            new SupplierSeed(EastHospitalCode, "DEMO-SUP-001", "东院医械供应链（演示）", "苏州恒瑞医疗器械有限公司（演示）"),
            new SupplierSeed(EastHospitalCode, "DEMO-SUP-002", "东院安泰卫材（演示）", "河南安泰卫材有限公司（演示）"),
            new SupplierSeed(EastHospitalCode, "DEMO-SUP-003", "东院博康检验（演示）", "深圳博康诊断科技有限公司（演示）")
        };

        var entities = seeds.Select(seed => new Supplier
        {
            HospitalId = hospitalIds[seed.HospitalCode],
            SupplierName = seed.Name,
            SupplierCode = seed.Code,
            Manufacturer = seed.Manufacturer,
            ContactPerson = "演示联系人",
            Phone = "000-00000000",
            IsDeleted = false,
            CreateTime = now,
            UpdateTime = now
        }).ToList();

        _db.Suppliers.AddRange(entities);
        await _db.SaveChangesAsync(cancellationToken);

        var result = new Dictionary<(string, string), Supplier>();
        for (var index = 0; index < seeds.Length; index++)
        {
            result[(seeds[index].HospitalCode, seeds[index].Code)] = entities[index];
        }

        return result;
    }

    private int AddStockBatches(
        MaterialSeed seed,
        SpdMaterialMain material,
        long hospitalId,
        IReadOnlyDictionary<(string HospitalCode, string DeptCode), Department> departmentsByKey,
        DateOnly today,
        DateTime now,
        int index)
    {
        var primaryDepartment = departmentsByKey[(seed.HospitalCode, seed.PrimaryDeptCode)];
        var secondaryCode = seed.HospitalCode == MainHospitalCode
            ? seed.PrimaryDeptCode == "DEMO-DEPT-CSSD" ? "DEMO-DEPT-OR" : "DEMO-DEPT-CSSD"
            : seed.PrimaryDeptCode == "DEMO-DEPT-CSSD" ? "DEMO-DEPT-SURG" : "DEMO-DEPT-CSSD";
        var secondaryDepartment = departmentsByKey[(seed.HospitalCode, secondaryCode)];

        if (seed.StockQuantity <= 0)
        {
            _db.MaterialStocks.Add(new MaterialStock
            {
                HospitalId = hospitalId,
                DeptId = primaryDepartment.Id,
                MaterialId = material.Id,
                UdiCode = seed.UdiCode,
                StockNum = 0,
                StorageLoc = $"A-{index + 1:D2}-01",
                ExpireDate = today.AddDays(seed.ExpiryInDays),
                IsDeleted = false,
                CreateTime = now,
                UpdateTime = now
            });
            return 1;
        }

        var primaryQuantity = Math.Round(seed.StockQuantity * 0.6m, 2, MidpointRounding.AwayFromZero);
        var secondaryQuantity = seed.StockQuantity - primaryQuantity;
        _db.MaterialStocks.Add(new MaterialStock
        {
            HospitalId = hospitalId,
            DeptId = primaryDepartment.Id,
            MaterialId = material.Id,
            UdiCode = seed.UdiCode,
            StockNum = primaryQuantity,
            StorageLoc = $"A-{index + 1:D2}-01",
            ExpireDate = today.AddDays(seed.ExpiryInDays),
            IsDeleted = false,
            CreateTime = now,
            UpdateTime = now
        });

        if (secondaryQuantity <= 0)
        {
            return 1;
        }

        _db.MaterialStocks.Add(new MaterialStock
        {
            HospitalId = hospitalId,
            DeptId = secondaryDepartment.Id,
            MaterialId = material.Id,
            UdiCode = seed.UdiCode,
            StockNum = secondaryQuantity,
            StorageLoc = $"B-{index + 1:D2}-02",
            ExpireDate = today.AddDays(seed.ExpiryInDays + 90),
            IsDeleted = false,
            CreateTime = now,
            UpdateTime = now
        });
        return 2;
    }

    private static List<IoEvent> BuildIoEvents(MaterialSeed seed, long materialId, DateTime now)
    {
        var events = new List<IoEvent>();
        var inboundTotal = seed.StockQuantity + seed.MonthlyOutboundQty;
        var inboundCount = seed.IncludeTodayInbound ? 3 : 2;
        var inboundQuantities = SplitEvenly(inboundTotal, inboundCount);
        var inboundDays = seed.IncludeTodayInbound ? new[] { -55, -42, 0 } : new[] { -55, -42 };

        for (var index = 0; index < inboundQuantities.Length; index++)
        {
            if (inboundQuantities[index] <= 0)
            {
                continue;
            }

            var dayOffset = inboundDays[index];
            var at = dayOffset == 0
                ? DateTime.Today.AddHours(8).AddMinutes(5 + materialId % 40)
                : DateTime.Today.AddDays(dayOffset).AddHours(8 + index).AddMinutes(materialId % 45);
            events.Add(new IoEvent(
                at,
                index == 1 ? "调拨入库" : "采购入库",
                inboundQuantities[index]));
        }

        var outboundDays = seed.IncludeTodayOutbound
            ? new[] { 27, 21, 14, 7, 0 }
            : new[] { 28, 22, 16, 10, 3 };
        var outboundQuantities = SplitEvenly(seed.MonthlyOutboundQty, outboundDays.Length);

        for (var index = 0; index < outboundQuantities.Length; index++)
        {
            if (outboundQuantities[index] <= 0)
            {
                continue;
            }

            var dayOffset = outboundDays[index];
            var at = dayOffset == 0
                ? DateTime.Today.AddHours(14).AddMinutes(10 + materialId % 40)
                : DateTime.Today.AddDays(-dayOffset).AddHours(10 + index).AddMinutes(materialId % 35);
            events.Add(new IoEvent(at, index == 3 ? "科室调拨" : "临床领用", -outboundQuantities[index]));
        }

        return events.OrderBy(item => item.At).ToList();
    }

    private static decimal[] SplitEvenly(decimal total, int count)
    {
        var values = new decimal[count];
        if (count <= 0 || total <= 0)
        {
            return values;
        }

        var baseValue = Math.Floor(total / count);
        var remainder = total - baseValue * count;
        for (var index = 0; index < count; index++)
        {
            values[index] = baseValue;
        }

        values[^1] += remainder;
        return values;
    }

    private static string StorageConditionFor(string category) => category switch
    {
        "检验耗材" => "2~8℃冷藏、避光防潮保存",
        "手术耗材" => "常温、干燥、避光保存",
        _ => "常温、干燥、通风处保存"
    };

    private static string ValidPeriodFor(string category) => category switch
    {
        "检验耗材" => "12 个月",
        "手术耗材" => "36 个月",
        _ => "24 个月"
    };

    private static IReadOnlyList<MaterialSeed> BuildMaterialSeeds()
    {
        static MaterialSeed Main(
            int sequence,
            string name,
            string brand,
            string spec,
            string category,
            string supplierCode,
            decimal price,
            decimal stock,
            int expiryDays,
            string dept,
            decimal monthlyOut,
            bool todayOut = false,
            bool todayIn = false,
            decimal turnoverDays = 18,
            int delayCount = 0) =>
            new(
                HospitalCode: MainHospitalCode,
                UdiCode: $"DEMO-UDI-H1-{sequence:D4}",
                InsuranceCode: $"DEMO-MI-H1-{sequence:D4}",
                Name: name,
                Brand: brand,
                SpecModel: spec,
                Category: category,
                SupplierCode: supplierCode,
                Price: price,
                StockQuantity: stock,
                ExpiryInDays: expiryDays,
                PrimaryDeptCode: dept,
                MonthlyOutboundQty: monthlyOut,
                IncludeTodayOutbound: todayOut,
                IncludeTodayInbound: todayIn,
                TurnOverDays: turnoverDays,
                DeliveryDelayCount: delayCount);

        static MaterialSeed East(
            int sequence,
            string name,
            string brand,
            string spec,
            string category,
            string supplierCode,
            decimal price,
            decimal stock,
            int expiryDays,
            string dept,
            decimal monthlyOut,
            bool todayOut = false,
            bool todayIn = false,
            decimal turnoverDays = 18,
            int delayCount = 0) =>
            new(
                HospitalCode: EastHospitalCode,
                UdiCode: $"DEMO-UDI-H2-{sequence:D4}",
                InsuranceCode: $"DEMO-MI-H2-{sequence:D4}",
                Name: name,
                Brand: brand,
                SpecModel: spec,
                Category: category,
                SupplierCode: supplierCode,
                Price: price,
                StockQuantity: stock,
                ExpiryInDays: expiryDays,
                PrimaryDeptCode: dept,
                MonthlyOutboundQty: monthlyOut,
                IncludeTodayOutbound: todayOut,
                IncludeTodayInbound: todayIn,
                TurnOverDays: turnoverDays,
                DeliveryDelayCount: delayCount);

        return
        [
            Main(1, "一次性使用无菌注射器", "威高（演示）", "5ml · 100支/盒", "注射穿刺", "DEMO-SUP-001", 0.42m, 260m, 420, "DEMO-DEPT-OR", 80m, todayOut: true, todayIn: true, turnoverDays: 16),
            Main(2, "一次性使用输液器 带针", "康德莱（演示）", "0.7mm · 25支/盒", "注射穿刺", "DEMO-SUP-001", 4.60m, 24m, 180, "DEMO-DEPT-CARD", 120m, todayOut: true, turnoverDays: 7),
            Main(3, "静脉留置针", "BD（演示）", "24G · 50支/盒", "注射穿刺", "DEMO-SUP-001", 12.80m, 0m, 300, "DEMO-DEPT-CARD", 60m, turnoverDays: 0),
            Main(4, "可吸收性外科缝线", "强生（演示）", "3-0 · 12包/盒", "手术耗材", "DEMO-SUP-001", 38.50m, 56m, 500, "DEMO-DEPT-OR", 28m, turnoverDays: 22),
            Main(5, "一次性使用无菌手术刀片", "金环（演示）", "15# · 100片/盒", "手术耗材", "DEMO-SUP-001", 6.20m, 40m, 24, "DEMO-DEPT-OR", 18m, todayIn: true, turnoverDays: 19),
            Main(6, "腹腔镜穿刺器", "康基（演示）", "10mm · 1套/盒", "手术耗材", "DEMO-SUP-001", 185m, 22m, 400, "DEMO-DEPT-OR", 8m, turnoverDays: 25),
            Main(7, "中心静脉导管", "驼人（演示）", "双腔 7Fr · 1套/盒", "手术耗材", "DEMO-SUP-001", 96m, 4m, 260, "DEMO-DEPT-OR", 24m, todayOut: true, turnoverDays: 6),
            Main(8, "医用外科口罩", "稳健（演示）", "挂耳式 · 50只/盒", "防护耗材", "DEMO-SUP-002", 0.65m, 2200m, 520, "DEMO-DEPT-CSSD", 840m, turnoverDays: 14),
            Main(9, "一次性医用检查手套", "英科（演示）", "M号 · 100只/盒", "防护耗材", "DEMO-SUP-002", 0.90m, 80m, 280, "DEMO-DEPT-CSSD", 600m, todayOut: true, delayCount: 1, turnoverDays: 5),
            Main(10, "无菌纱布块", "振德（演示）", "8×8cm · 100片/袋", "敷料耗材", "DEMO-SUP-002", 1.20m, 36m, -12, "DEMO-DEPT-OR", 20m, delayCount: 1, turnoverDays: 30),
            Main(11, "血糖试纸", "罗氏（演示）", "50片/筒", "检验耗材", "DEMO-SUP-003", 1.80m, 30m, 18, "DEMO-DEPT-LAB", 180m, todayOut: true, delayCount: 1, turnoverDays: 4),
            Main(12, "生化试剂盒 肝功", "迈瑞（演示）", "R1 60ml×2 / R2 20ml×2", "检验耗材", "DEMO-SUP-003", 138m, 16m, 150, "DEMO-DEPT-LAB", 6m, turnoverDays: 20),
            Main(13, "一次性使用病毒采样管", "之江（演示）", "5ml · 50支/盒", "检验耗材", "DEMO-SUP-003", 3.50m, 180m, 210, "DEMO-DEPT-LAB", 75m, turnoverDays: 17),
            Main(14, "光固化复合树脂", "3M（演示）", "A2色 · 4g/支", "口腔耗材", "DEMO-SUP-002", 158m, 12m, 200, "DEMO-DEPT-OR", 3m, turnoverDays: 28),
            East(1, "一次性使用无菌注射器", "威高（演示）", "10ml · 100支/盒", "注射穿刺", "DEMO-SUP-001", 0.58m, 180m, 320, "DEMO-DEPT-SURG", 60m, todayOut: true, turnoverDays: 18),
            East(2, "一次性使用手术衣", "安泰（演示）", "标准型 · 10件/箱", "手术耗材", "DEMO-SUP-001", 18.60m, 90m, 260, "DEMO-DEPT-SURG", 150m, todayOut: true, delayCount: 1, turnoverDays: 8),
            East(3, "无菌敷贴", "安泰（演示）", "10×10cm · 50片/盒", "敷料耗材", "DEMO-SUP-001", 2.40m, 420m, 500, "DEMO-DEPT-CSSD", 300m, turnoverDays: 21),
            East(4, "一次性真空采血管 EDTA", "博康（演示）", "紫盖 2ml · 100支/盒", "检验耗材", "DEMO-SUP-002", 1.10m, 65m, 90, "DEMO-DEPT-LAB", 240m, todayIn: true, turnoverDays: 12),
            East(5, "流感抗原检测试剂盒", "博康（演示）", "20人份/盒", "检验耗材", "DEMO-SUP-003", 42m, 0m, 210, "DEMO-DEPT-LAB", 90m, turnoverDays: 0, delayCount: 1)
        ];
    }

    private sealed record HospitalSeed(string Code, string Name, string ContactInfo);

    private sealed record DepartmentSeed(string HospitalCode, string Code, string Name, string Type);

    private sealed record StaffSeed(
        string HospitalCode,
        string DeptCode,
        string StaffNo,
        string Name,
        string Title);

    private sealed record SupplierSeed(
        string HospitalCode,
        string Code,
        string Name,
        string Manufacturer);

    private sealed record MaterialSeed(
        string HospitalCode,
        string UdiCode,
        string InsuranceCode,
        string Name,
        string Brand,
        string SpecModel,
        string Category,
        string SupplierCode,
        decimal Price,
        decimal StockQuantity,
        int ExpiryInDays,
        string PrimaryDeptCode,
        decimal MonthlyOutboundQty,
        bool IncludeTodayOutbound,
        bool IncludeTodayInbound,
        decimal TurnOverDays,
        int DeliveryDelayCount);

    private sealed record IoEvent(DateTime At, string IoType, decimal Quantity);

    private sealed record BaseCounts(int Hospitals, int Departments, int Suppliers, int Materials)
    {
        public int Total => Hospitals + Departments + Suppliers + Materials;
    }

    private sealed record SeedSummary(
        int Hospitals,
        int Departments,
        int Staff,
        int Suppliers,
        int Materials,
        int Stocks,
        int IoLogs);
}
