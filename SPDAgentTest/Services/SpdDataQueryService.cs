using Microsoft.EntityFrameworkCore;
using SPDAgent.Contracts;
using SPDAgentTest.Data;
using SPDAgentTest.Models.Entities;

namespace SPDAgentTest.Services;

/// <summary>基于 EF Core 和 MySQL 的 SPD 查询服务。</summary>
public sealed class SpdDataQueryService : ISpdDataQueryService
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 200;
    private const int FlowLookbackDays = 60;
    private const int ConsumptionLookbackDays = 30;

    private readonly SPDDbContext _db;

    public SpdDataQueryService(SPDDbContext db)
    {
        _db = db;
    }

    public async Task<bool> CanConnectAsync(CancellationToken cancellationToken) =>
        await _db.Database.CanConnectAsync(cancellationToken);

    public async Task<ConsumableListResponse> GetConsumablesAsync(
        ConsumableQuery query,
        CancellationToken cancellationToken)
    {
        var snapshot = await LoadSnapshotAsync(query.HospitalId, cancellationToken);
        var all = snapshot.Aggregates.Select(ToConsumableDto).ToList();
        var keyword = query.Keyword?.Trim() ?? string.Empty;
        var category = query.Category?.Trim() ?? string.Empty;

        var filtered = all
            .Where(item => category.Length == 0
                || string.Equals(category, "全部分类", StringComparison.OrdinalIgnoreCase)
                || string.Equals(item.Category, category, StringComparison.OrdinalIgnoreCase))
            .Where(item => !query.LowStockOnly || item.IsLowStock)
            .Where(item => keyword.Length == 0
                || item.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.Code.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.Brand.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.Supplier.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.Manufacturer.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.RegistrationNo.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(item => item.IsLowStock)
            .ThenBy(item => item.ExpiryDate ?? DateOnly.MaxValue)
            .ThenBy(item => item.Name, StringComparer.Ordinal)
            .ToList();

        var pageSize = query.PageSize <= 0
            ? DefaultPageSize
            : Math.Clamp(query.PageSize, 1, MaxPageSize);
        var page = Math.Max(query.Page, 1);
        var items = filtered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        var summary = new ConsumableSummaryDto(
            TotalCount: all.Count,
            StockValue: Math.Round(all.Sum(item => item.Price * item.StockQuantity), 2),
            LowStockCount: all.Count(item => item.IsLowStock),
            AverageTurnoverDays: AverageTurnover(all));

        var categories = all
            .Select(item => item.Category)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToList();

        return new ConsumableListResponse(items, page, pageSize, filtered.Count, summary, categories);
    }

    public async Task<ConsumableDto?> GetConsumableAsync(long id, CancellationToken cancellationToken)
    {
        var snapshot = await LoadSnapshotAsync(hospitalId: null, cancellationToken);
        var material = snapshot.Aggregates.FirstOrDefault(item => item.Material.Id == id);
        return material is null ? null : ToConsumableDto(material);
    }

    public async Task<AlertOverviewDto> GetAlertsAsync(long? hospitalId, CancellationToken cancellationToken)
    {
        var snapshot = await LoadSnapshotAsync(hospitalId, cancellationToken);
        var alerts = BuildAlerts(snapshot);
        var exposedMaterialIds = alerts.Select(item => item.MaterialId).Distinct().ToHashSet();
        var exposure = snapshot.Aggregates
            .Where(item => exposedMaterialIds.Contains(item.Material.Id))
            .Sum(item => item.Stock * ToConsumableDto(item).Price);

        return new AlertOverviewDto(alerts, Math.Round(exposure, 2), DateTimeOffset.Now);
    }

    public async Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(
        long? hospitalId,
        CancellationToken cancellationToken)
    {
        var snapshot = await LoadSnapshotAsync(hospitalId, cancellationToken);
        var materialBySupplier = snapshot.Aggregates
            .Where(item => item.Material.SupplierId.HasValue)
            .GroupBy(item => item.Material.SupplierId!.Value)
            .ToDictionary(group => group.Key, group => group.ToList());

        var rows = snapshot.Suppliers.Select(supplier =>
        {
            var materials = materialBySupplier.GetValueOrDefault(supplier.Id) ?? [];
            var amount = materials.Sum(item => item.Stock * ToConsumableDto(item).Price);
            var delayCount = materials.Sum(item => item.SupplyChain?.DeliveryDelayCount ?? 0);
            return new
            {
                Supplier = supplier,
                Materials = materials,
                Amount = amount,
                DelayCount = delayCount
            };
        }).ToList();

        var totalAmount = rows.Sum(row => row.Amount);
        return rows
            .OrderByDescending(row => row.Amount)
            .ThenBy(row => row.Supplier.SupplierName, StringComparer.Ordinal)
            .Select(row => new SupplierDto(
                Id: row.Supplier.Id,
                Name: row.Supplier.SupplierName,
                AmountShare: totalAmount <= 0 ? 0 : Math.Round(row.Amount * 100m / totalAmount, 1),
                OnTimeRate: null,
                PassRate: null,
                SkuCount: row.Materials.Count,
                DeliveryDelayCount: row.DelayCount,
                Status: row.Materials.Count == 0
                    ? "未供货"
                    : row.DelayCount > 0 ? "观察" : "正常"))
            .ToList();
    }

    public async Task<DashboardResponse> GetDashboardAsync(
        SpdTimeRange range,
        long? hospitalId,
        CancellationToken cancellationToken)
    {
        var snapshot = await LoadSnapshotAsync(hospitalId, cancellationToken);
        var consumables = snapshot.Aggregates.Select(ToConsumableDto).ToList();
        var alerts = BuildAlerts(snapshot);
        var (labels, inbound, outbound, previousInbound, previousOutbound) = BuildFlow(snapshot, range);

        var inboundAmount = inbound.Sum();
        var outboundAmount = outbound.Sum();
        var inboundDelta = PercentChange(inboundAmount, previousInbound);
        var outboundDelta = PercentChange(outboundAmount, previousOutbound);
        var averageTurnover = AverageTurnover(consumables);

        var kpis = new List<KpiDto>
        {
            new(
                Key: "out",
                Label: "出库金额",
                ValueText: outboundAmount.ToString("#,0.0"),
                Unit: "万元",
                Delta: Math.Round(outboundDelta, 1),
                Trend: TrendOf(outboundDelta),
                DeltaGood: outboundDelta <= 0,
                Footnote: $"较上一周期 {FormatDelta(outboundDelta)}",
                Spark: outbound),
            new(
                Key: "in",
                Label: "入库金额",
                ValueText: inboundAmount.ToString("#,0.0"),
                Unit: "万元",
                Delta: Math.Round(inboundDelta, 1),
                Trend: TrendOf(inboundDelta),
                DeltaGood: inboundDelta >= 0,
                Footnote: $"较上一周期 {FormatDelta(inboundDelta)}",
                Spark: inbound),
            new(
                Key: "turn",
                Label: "平均周转天数",
                ValueText: averageTurnover?.ToString("0.0") ?? "--",
                Unit: averageTurnover.HasValue ? "天" : string.Empty,
                Delta: 0,
                Trend: BusinessMetricTrend.Flat,
                DeltaGood: true,
                Footnote: averageTurnover.HasValue ? "来源于供应链运营知识库" : "暂无周转数据",
                Spark: BuildSpark(snapshot, FlowLookbackDays)),
            new(
                Key: "alert",
                Label: "库存与效期预警",
                ValueText: alerts.Count.ToString(),
                Unit: "项",
                Delta: 0,
                Trend: BusinessMetricTrend.Flat,
                DeltaGood: true,
                Footnote: $"覆盖 {alerts.Select(item => item.MaterialId).Distinct().Count()} 个品规",
                Spark: [])
        };

        var categoryShares = consumables
            .GroupBy(item => item.Category)
            .Select(group => new NamedValueDto(
                group.Key,
                Math.Round((double)(group.Sum(item => item.Price * item.StockQuantity) / 10000m), 2)))
            .Where(item => item.Value > 0)
            .OrderByDescending(item => item.Value)
            .Take(6)
            .ToList();

        var departmentRanking = BuildDepartmentRanking(snapshot);
        var turnoverDto = new TurnoverDto(
            AverageDays: averageTurnover,
            TargetDays: 21,
            MaterialCount: consumables.Count,
            Caption: averageTurnover.HasValue
                ? "按运营知识库周转天数与当前库存估算"
                : "尚无可用于计算周转的库存和消耗数据");

        return new DashboardResponse(
            Range: range,
            RangeLabel: RangeLabel(range),
            GeneratedAt: DateTimeOffset.Now,
            Kpis: kpis,
            FlowLabels: labels,
            FlowSeries:
            [
                new TrendSeriesDto("入库", inbound),
                new TrendSeriesDto("出库", outbound)
            ],
            CategoryShares: categoryShares,
            DepartmentRanking: departmentRanking,
            Turnover: turnoverDto,
            Alerts: alerts,
            LiveEvents: BuildLiveEvents(snapshot, 12),
            StockHeat: BuildHeat(snapshot),
            Insights: BuildInsights(snapshot, consumables, alerts, categoryShares));
    }

    public async Task<IReadOnlyList<LiveEventDto>> GetLiveEventsAsync(
        long? hospitalId,
        int limit,
        CancellationToken cancellationToken)
    {
        var snapshot = await LoadSnapshotAsync(hospitalId, cancellationToken);
        return BuildLiveEvents(snapshot, Math.Clamp(limit, 1, 50));
    }

    private async Task<DataSnapshot> LoadSnapshotAsync(long? hospitalId, CancellationToken cancellationToken)
    {
        var materialQuery = _db.SpdMaterialMains.AsNoTracking().Where(item => !item.IsDeleted);
        if (hospitalId.HasValue)
        {
            materialQuery = materialQuery.Where(item => item.HospitalId == hospitalId.Value);
        }

        var supplierQuery = _db.Suppliers.AsNoTracking().Where(item => !item.IsDeleted);
        if (hospitalId.HasValue)
        {
            supplierQuery = supplierQuery.Where(item => item.HospitalId == hospitalId.Value);
        }

        var departmentQuery = _db.Departments.AsNoTracking().Where(item => !item.IsDeleted);
        if (hospitalId.HasValue)
        {
            departmentQuery = departmentQuery.Where(item => item.HospitalId == hospitalId.Value);
        }

        var materials = await materialQuery.OrderBy(item => item.Id).ToListAsync(cancellationToken);
        var suppliers = await supplierQuery.OrderBy(item => item.SupplierName).ToListAsync(cancellationToken);
        var departments = await departmentQuery.OrderBy(item => item.DeptName).ToListAsync(cancellationToken);
        var materialIds = materials.Select(item => item.Id).ToList();

        if (materialIds.Count == 0)
        {
            return new DataSnapshot(materials, suppliers, departments, [], [], [], [], []);
        }

        var stocks = await _db.MaterialStocks
            .AsNoTracking()
            .Where(item => !item.IsDeleted && materialIds.Contains(item.MaterialId))
            .ToListAsync(cancellationToken);

        var costs = await _db.FinCosts
            .AsNoTracking()
            .Where(item => materialIds.Contains(item.MaterialId)
                && item.StatMonth >= DateOnly.FromDateTime(DateTime.Today.AddMonths(-12)))
            .ToListAsync(cancellationToken);

        var supplyChains = await _db.SpdSupplyChains
            .AsNoTracking()
            .Where(item => materialIds.Contains(item.MaterialId)
                && item.StatMonth >= DateOnly.FromDateTime(DateTime.Today.AddMonths(-12)))
            .ToListAsync(cancellationToken);

        var udiRows = await _db.MaterialUdis
            .AsNoTracking()
            .Where(item => !item.IsDeleted && materialIds.Contains(item.MaterialId))
            .ToListAsync(cancellationToken);

        var ioLogs = await _db.MaterialIoLogs
            .AsNoTracking()
            .Where(item => materialIds.Contains(item.MaterialId)
                && item.CreateTime >= DateTime.Today.AddDays(-FlowLookbackDays))
            .OrderByDescending(item => item.CreateTime)
            .ToListAsync(cancellationToken);

        var supplierMap = suppliers.ToDictionary(item => item.Id);
        var stockMap = stocks.GroupBy(item => item.MaterialId).ToDictionary(group => group.Key, group => group.ToList());
        var costMap = costs
            .GroupBy(item => item.MaterialId)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(item => item.StatMonth).First());
        var chainMap = supplyChains
            .GroupBy(item => item.MaterialId)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(item => item.StatMonth).First());
        var udiMap = udiRows
            .GroupBy(item => item.MaterialId)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(item => item.UpdateTime ?? item.CreateTime).First());
        var logMap = ioLogs.GroupBy(item => item.MaterialId).ToDictionary(group => group.Key, group => group.ToList());
        var consumptionCutoff = DateTime.Today.AddDays(-ConsumptionLookbackDays);

        var aggregates = new List<MaterialAggregate>(materials.Count);
        foreach (var material in materials)
        {
            var materialStocks = stockMap.GetValueOrDefault(material.Id) ?? [];
            var materialLogs = logMap.GetValueOrDefault(material.Id) ?? [];
            var monthlyOut = materialLogs
                .Where(item => item.CreateTime >= consumptionCutoff && IsOutbound(item.IoType))
                .Sum(item => Math.Abs(item.IoNum));
            var stock = materialStocks.Sum(item => item.StockNum);
            var lastMonthAverage = monthlyOut / ConsumptionLookbackDays;
            var suggestedSafetyStock = lastMonthAverage <= 0
                ? 0
                : Math.Ceiling(lastMonthAverage * 7);

            Supplier? supplier = null;
            if (material.SupplierId.HasValue)
            {
                supplierMap.TryGetValue(material.SupplierId.Value, out supplier);
            }

            var supplyChain = chainMap.GetValueOrDefault(material.Id);
            int? turnoverDays = supplyChain?.TurnOverDays.HasValue == true
                ? (int)Math.Round(supplyChain.TurnOverDays.Value, MidpointRounding.AwayFromZero)
                : lastMonthAverage > 0
                    ? (int)Math.Round(stock / lastMonthAverage, MidpointRounding.AwayFromZero)
                    : null;

            aggregates.Add(new MaterialAggregate(
                Material: material,
                Supplier: supplier,
                Cost: costMap.GetValueOrDefault(material.Id),
                Udi: udiMap.GetValueOrDefault(material.Id),
                SupplyChain: supplyChain,
                Stock: stock,
                SuggestedSafetyStock: suggestedSafetyStock,
                ExpiryDate: materialStocks
                    .Where(item => item.ExpireDate.HasValue)
                    .Select(item => item.ExpireDate)
                    .Min(),
                MonthlyOut: monthlyOut,
                TurnoverDays: turnoverDays));
        }

        return new DataSnapshot(materials, suppliers, departments, aggregates, stocks, ioLogs, costs, supplyChains);
    }

    private static ConsumableDto ToConsumableDto(MaterialAggregate item)
    {
        var price = item.Cost?.SettlePrice
            ?? item.Cost?.PurchasePrice
            ?? item.Udi?.SettlePrice
            ?? item.Udi?.PurchasePrice
            ?? item.Udi?.VolumeBuyPrice
            ?? 0;
        var code = item.Udi?.MedicalInsuranceCode
            ?? item.Udi?.UdiCode
            ?? $"MAT-{item.Material.Id:D6}";

        return new ConsumableDto(
            Id: item.Material.Id,
            Code: code,
            Name: item.Material.MaterialName,
            Brand: item.Material.Brand?.Trim() ?? string.Empty,
            Specification: item.Material.SpecModel ?? string.Empty,
            Unit: string.Empty,
            Category: string.IsNullOrWhiteSpace(item.Material.MaterialType) ? "未分类" : item.Material.MaterialType,
            Manufacturer: item.Supplier?.Manufacturer ?? item.Material.Brand ?? string.Empty,
            RegistrationNo: item.Material.RegisterNo ?? string.Empty,
            Supplier: item.Supplier?.SupplierName ?? "未关联供应商",
            Price: price,
            StockQuantity: item.Stock,
            SuggestedSafetyStock: item.SuggestedSafetyStock,
            ExpiryDate: item.ExpiryDate,
            TurnoverDays: item.TurnoverDays,
            MonthlyOut: item.MonthlyOut,
            IsLowStock: item.SuggestedSafetyStock > 0 && item.Stock < item.SuggestedSafetyStock);
    }

    private static IReadOnlyList<AlertDto> BuildAlerts(DataSnapshot snapshot)
    {
        var alerts = new List<AlertDto>();
        var today = DateOnly.FromDateTime(DateTime.Today);

        foreach (var item in snapshot.Aggregates)
        {
            var material = ToConsumableDto(item);
            var daysToExpiry = material.ExpiryDate?.DayNumber - today.DayNumber;

            if (material.StockQuantity <= 0)
            {
                alerts.Add(ToAlert(
                    material,
                    "缺货",
                    BusinessAlertLevel.Critical,
                    "当前没有可用库存",
                    "立即核对在途与科室库存，并生成紧急补货申请",
                    daysToExpiry));
            }
            else if (material.IsLowStock)
            {
                alerts.Add(ToAlert(
                    material,
                    "低库存",
                    BusinessAlertLevel.Warning,
                    $"库存低于近 30 天消耗推算的 7 日备货线（{material.SuggestedSafetyStock:#,0.##}）",
                    "结合在途数量确认补货点，优先保障临床用量",
                    daysToExpiry));
            }

            if (daysToExpiry is null)
            {
                continue;
            }

            if (daysToExpiry < 0)
            {
                alerts.Add(ToAlert(
                    material,
                    "已过期",
                    BusinessAlertLevel.Critical,
                    $"库存批次已过期 {Math.Abs(daysToExpiry.Value)} 天",
                    "立即冻结并隔离过期批次，启动报废和原因复核",
                    daysToExpiry));
            }
            else if (daysToExpiry <= 90)
            {
                var severity = daysToExpiry <= 30 ? BusinessAlertLevel.Critical : BusinessAlertLevel.Warning;
                alerts.Add(ToAlert(
                    material,
                    "近效期",
                    severity,
                    $"距最早批次有效期 {daysToExpiry} 天",
                    daysToExpiry <= 30 ? "优先消耗近效期批次，必要时安排调拨" : "纳入近效期清单并持续跟踪",
                    daysToExpiry));
            }
        }

        return alerts
            .OrderBy(item => item.Severity)
            .ThenBy(item => item.DaysToExpiry ?? int.MaxValue)
            .ThenBy(item => item.Name, StringComparer.Ordinal)
            .ToList();
    }

    private static AlertDto ToAlert(
        ConsumableDto material,
        string kind,
        BusinessAlertLevel severity,
        string message,
        string suggestion,
        int? daysToExpiry) =>
        new(
            MaterialId: material.Id,
            Code: material.Code,
            Name: material.Name,
            Kind: kind,
            Severity: severity,
            Message: message,
            Stock: material.StockQuantity,
            SuggestedSafetyStock: material.SuggestedSafetyStock,
            DaysToExpiry: daysToExpiry,
            Suggestion: suggestion,
            ExposureValue: Math.Round(material.StockQuantity * material.Price, 2));

    private static (IReadOnlyList<string> Labels, IReadOnlyList<double> Inbound, IReadOnlyList<double> Outbound, double PreviousInbound, double PreviousOutbound) BuildFlow(
        DataSnapshot snapshot,
        SpdTimeRange range)
    {
        var today = DateTime.Today;
        var currentStart = range switch
        {
            SpdTimeRange.Today => today,
            SpdTimeRange.Week => today.AddDays(-6),
            _ => today.AddDays(-29)
        };
        var pointCount = range == SpdTimeRange.Today ? 24 : range == SpdTimeRange.Week ? 7 : 30;
        var previousStart = range switch
        {
            SpdTimeRange.Today => today.AddDays(-1),
            SpdTimeRange.Week => today.AddDays(-13),
            _ => today.AddDays(-59)
        };
        var previousEnd = currentStart;
        var labels = range == SpdTimeRange.Today
            ? Enumerable.Range(0, 24).Select(hour => $"{hour:00}:00").ToList()
            : Enumerable.Range(0, pointCount).Select(offset => currentStart.AddDays(offset).ToString("MM-dd")).ToList();
        var inbound = Enumerable.Repeat(0d, pointCount).ToList();
        var outbound = Enumerable.Repeat(0d, pointCount).ToList();
        var costMap = snapshot.Aggregates.ToDictionary(item => item.Material.Id, item => ToConsumableDto(item).Price);
        double previousInbound = 0;
        double previousOutbound = 0;

        foreach (var log in snapshot.IoLogs)
        {
            var amount = (double)(Math.Abs(log.IoNum) * costMap.GetValueOrDefault(log.MaterialId) / 10000m);
            if (log.CreateTime >= currentStart && log.CreateTime < today.AddDays(1))
            {
                var index = range == SpdTimeRange.Today
                    ? log.CreateTime.Hour
                    : (log.CreateTime.Date - currentStart).Days;
                if (index < 0 || index >= pointCount)
                {
                    continue;
                }

                if (IsInbound(log.IoType))
                {
                    inbound[index] += amount;
                }
                else
                {
                    outbound[index] += amount;
                }
            }
            else if (log.CreateTime >= previousStart && log.CreateTime < previousEnd)
            {
                if (IsInbound(log.IoType))
                {
                    previousInbound += amount;
                }
                else
                {
                    previousOutbound += amount;
                }
            }
        }

        return (
            labels,
            inbound.Select(value => Math.Round(value, 3)).ToList(),
            outbound.Select(value => Math.Round(value, 3)).ToList(),
            Math.Round(previousInbound, 3),
            Math.Round(previousOutbound, 3));
    }

    private static IReadOnlyList<double> BuildSpark(DataSnapshot snapshot, int days)
    {
        var values = new List<double>();
        var costMap = snapshot.Aggregates.ToDictionary(item => item.Material.Id, item => ToConsumableDto(item).Price);
        for (var offset = days - 1; offset >= 0; offset--)
        {
            var date = DateTime.Today.AddDays(-offset);
            var next = date.AddDays(1);
            var amount = snapshot.IoLogs
                .Where(item => item.CreateTime >= date && item.CreateTime < next && IsOutbound(item.IoType))
                .Sum(item => (double)(Math.Abs(item.IoNum) * costMap.GetValueOrDefault(item.MaterialId) / 10000m));
            values.Add(Math.Round(amount, 3));
        }

        return values;
    }

    private static IReadOnlyList<RankingDto> BuildDepartmentRanking(DataSnapshot snapshot)
    {
        var materialMap = snapshot.Aggregates.ToDictionary(item => item.Material.Id, item => ToConsumableDto(item));
        var departmentMap = snapshot.Departments.ToDictionary(item => item.Id, item => item.DeptName);
        var totalValue = snapshot.Stocks
            .Where(item => item.DeptId.HasValue && materialMap.ContainsKey(item.MaterialId))
            .Sum(item => item.StockNum * materialMap[item.MaterialId].Price);

        return snapshot.Stocks
            .Where(item => item.DeptId.HasValue && materialMap.ContainsKey(item.MaterialId))
            .GroupBy(item => item.DeptId!.Value)
            .Select(group => new
            {
                Name = departmentMap.GetValueOrDefault(group.Key, $"科室 {group.Key}"),
                Value = group.Sum(item => item.StockNum * materialMap[item.MaterialId].Price)
            })
            .OrderByDescending(item => item.Value)
            .Take(8)
            .Select(item => new RankingDto(
                Label: item.Name,
                Value: Math.Round((double)item.Value / 10000, 2),
                Unit: "万",
                Sub: totalValue <= 0 ? "库存金额" : $"占当前库存 {item.Value * 100m / totalValue:0.0}%"))
            .ToList();
    }

    private static IReadOnlyList<LiveEventDto> BuildLiveEvents(DataSnapshot snapshot, int limit)
    {
        var materialMap = snapshot.Materials.ToDictionary(item => item.Id, item => item.MaterialName);
        return snapshot.IoLogs
            .OrderByDescending(item => item.CreateTime)
            .Take(limit)
            .Select(item =>
            {
                var inbound = IsInbound(item.IoType);
                var kind = inbound ? "入库" : "出库";
                return new LiveEventDto(
                    At: item.CreateTime,
                    Kind: kind,
                    Title: materialMap.GetValueOrDefault(item.MaterialId, $"耗材 {item.MaterialId}"),
                    Detail: $"{item.IoType} {Math.Abs(item.IoNum):#,0.##} · 单号 {item.BizRefNo ?? "未关联"}",
                    Severity: BusinessAlertLevel.Info);
            })
            .ToList();
    }

    private static IReadOnlyList<HeatCellDto> BuildHeat(DataSnapshot snapshot)
    {
        if (snapshot.IoLogs.Count == 0)
        {
            return [];
        }

        var buckets = new int[7, 8];
        foreach (var log in snapshot.IoLogs)
        {
            var row = ((int)log.CreateTime.DayOfWeek + 6) % 7;
            var column = Math.Clamp(log.CreateTime.Hour / 3, 0, 7);
            buckets[row, column]++;
        }

        var max = buckets.Cast<int>().DefaultIfEmpty(0).Max();
        if (max == 0)
        {
            return [];
        }

        var cells = new List<HeatCellDto>(56);
        for (var row = 0; row < 7; row++)
        {
            for (var column = 0; column < 8; column++)
            {
                cells.Add(new HeatCellDto(row, column, Math.Round(buckets[row, column] / (double)max, 2)));
            }
        }

        return cells;
    }

    private static IReadOnlyList<string> BuildInsights(
        DataSnapshot snapshot,
        IReadOnlyList<ConsumableDto> consumables,
        IReadOnlyList<AlertDto> alerts,
        IReadOnlyList<NamedValueDto> categoryShares)
    {
        if (consumables.Count == 0)
        {
            return
            [
                "当前院区尚未同步耗材主数据，页面已切换到真实空状态。",
                "请先通过 SPD 主数据接口或数据库同步作业导入耗材、库存和供应商信息。",
                "数据同步完成后，本页的指标、趋势与预警将由后端实时聚合。"
            ];
        }

        var insights = new List<string>();
        var critical = alerts.Count(item => item.Severity == BusinessAlertLevel.Critical);
        var lowStock = alerts.Count(item => item.Kind is "缺货" or "低库存");
        var expiring = alerts.Count(item => item.Kind is "近效期" or "已过期");
        var topCategory = categoryShares.FirstOrDefault();

        insights.Add(critical > 0
            ? $"当前有 {critical} 项紧急预警，建议优先处理缺货和已过期批次。"
            : "当前没有紧急库存或效期预警，供应风险处于可控范围。");

        if (lowStock > 0)
        {
            insights.Add($"共有 {lowStock} 项库存低于按近 30 天消耗推算的 7 日备货线。");
        }

        if (expiring > 0)
        {
            insights.Add($"共有 {expiring} 项存在近效期或过期风险，需结合批次消耗计划处理。");
        }

        if (topCategory is not null)
        {
            insights.Add($"{topCategory.Label} 占当前库存金额最高，约 {topCategory.Value:#,0.0} 万元。");
        }

        if (snapshot.IoLogs.Count == 0)
        {
            insights.Add("近 60 天没有出入库作业记录，趋势、热力和实时事件暂无可展示数据。");
        }

        return insights.Take(5).ToList();
    }

    private static double? AverageTurnover(IReadOnlyList<ConsumableDto> items)
    {
        var values = items.Where(item => item.TurnoverDays.HasValue).Select(item => item.TurnoverDays!.Value).ToList();
        return values.Count == 0 ? null : Math.Round(values.Average(), 1);
    }

    private static bool IsInbound(string ioType) =>
        ioType.Contains("入库", StringComparison.OrdinalIgnoreCase)
        || ioType.Contains("调入", StringComparison.OrdinalIgnoreCase)
        || ioType.Contains("退回", StringComparison.OrdinalIgnoreCase);

    private static bool IsOutbound(string ioType) => !IsInbound(ioType);

    private static double PercentChange(double current, double previous) =>
        previous <= 0 ? current > 0 ? 100 : 0 : (current - previous) / previous * 100;

    private static BusinessMetricTrend TrendOf(double delta) => delta switch
    {
        > 0.05 => BusinessMetricTrend.Up,
        < -0.05 => BusinessMetricTrend.Down,
        _ => BusinessMetricTrend.Flat
    };

    private static string FormatDelta(double delta) => delta switch
    {
        > 0.05 => $"上升 {delta:0.0}%",
        < -0.05 => $"下降 {Math.Abs(delta):0.0}%",
        _ => "基本持平"
    };

    private static string RangeLabel(SpdTimeRange range) => range switch
    {
        SpdTimeRange.Today => "今日",
        SpdTimeRange.Week => "近 7 日",
        _ => "近 30 日"
    };

    private sealed record DataSnapshot(
        IReadOnlyList<SpdMaterialMain> Materials,
        IReadOnlyList<Supplier> Suppliers,
        IReadOnlyList<Department> Departments,
        IReadOnlyList<MaterialAggregate> Aggregates,
        IReadOnlyList<MaterialStock> Stocks,
        IReadOnlyList<MaterialIoLog> IoLogs,
        IReadOnlyList<FinCost> Costs,
        IReadOnlyList<SpdSupplyChain> SupplyChains);

    private sealed record MaterialAggregate(
        SpdMaterialMain Material,
        Supplier? Supplier,
        FinCost? Cost,
        MaterialUdi? Udi,
        SpdSupplyChain? SupplyChain,
        decimal Stock,
        decimal SuggestedSafetyStock,
        DateOnly? ExpiryDate,
        decimal MonthlyOut,
        int? TurnoverDays);
}
