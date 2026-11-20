using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Data;

namespace RepairShop.Web.Logic;

public record MasterLoadRow(string Master, string Specialization, int Orders, int Completed, int InProgress, decimal WorksRevenue, decimal Commission);
public record MonthRevenueRow(int Year, int Month, int Payments, decimal Amount, decimal Avg);
public record DebtorRow(int OrderId, string Client, string Phone, string Device, string Status, decimal Total, decimal Paid, decimal Debt);
public record LowStockRow(string Article, string Name, int StockQty, int UsedQty, decimal Price);
public record PopularServiceRow(string Service, int Times, decimal Revenue, decimal AvgPrice);
public record ClientStatRow(string Client, string Phone, int Devices, int Orders, decimal Paid, DateTime? LastVisit);
public record RepairTimeRow(string DeviceType, int Completed, double AvgHours, double MaxHours);

/// <summary>Звіт разом із SQL, який EF Core згенерував для нього (показується на сторінці звітів).</summary>
public record Report<T>(IReadOnlyList<T> Rows, string Sql);

/// <summary>
/// Інформаційно-пошукові запити (фільтрація, групування, агрегування) на LINQ.
/// EF Core транслює кожен запит в один SQL-запит до SQL Server.
/// Фільтрація та сортування виконуються над анонімною проекцією, а в DTO-запис
/// дані перетворюються останнім кроком — так увесь запит виконується на сервері БД.
/// </summary>
public class ReportService(RepairShopContext db)
{
    static async Task<Report<T>> Run<T>(IQueryable<T> q) => new(await q.ToListAsync(), q.ToQueryString());

    /// <summary>1. Завантаженість і виручка майстрів за період.</summary>
    public Task<Report<MasterLoadRow>> MasterLoad(DateTime from, DateTime to, bool onlyActive)
    {
        var toExclusive = to.Date.AddDays(1);
        return Run(db.Masters
            .Where(m => !onlyActive || m.IsActive)
            .Select(m => new
            {
                m.FullName, m.Specialization, m.CommissionPct,
                Orders = m.Orders.Where(o => o.ReceivedAt >= from && o.ReceivedAt < toExclusive && o.Status != "скасовано"),
            })
            .Select(x => new
            {
                x.FullName, x.Specialization, x.CommissionPct,
                Count = x.Orders.Count(),
                Completed = x.Orders.Count(o => o.Status == "готово" || o.Status == "видано"),
                Works = x.Orders.SelectMany(o => o.Services).Sum(s => (decimal?)(s.Price * s.Quantity)) ?? 0,
            })
            .OrderByDescending(x => x.Works)
            .Select(x => new MasterLoadRow(x.FullName, x.Specialization, x.Count, x.Completed, x.Count - x.Completed,
                x.Works, x.Works * x.CommissionPct / 100)));
    }

    /// <summary>2. Надходження коштів по місяцях (з фільтром за способом оплати).</summary>
    public Task<Report<MonthRevenueRow>> RevenueByMonth(string? method) => Run(db.Payments
        .Where(p => method == null || p.Method == method)
        .GroupBy(p => new { p.PaidAt.Year, p.PaidAt.Month })
        .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count(), Sum = g.Sum(p => p.Amount), Avg = g.Average(p => p.Amount) })
        .OrderBy(x => x.Year).ThenBy(x => x.Month)
        .Select(x => new MonthRevenueRow(x.Year, x.Month, x.Count, x.Sum, x.Avg)));

    /// <summary>3. Замовлення із заборгованістю (вартість робіт і запчастин більша за суму оплат).</summary>
    public Task<Report<DebtorRow>> Debtors(decimal minDebt) => Run(db.RepairOrders
        .Where(o => o.Status != "скасовано")
        .Select(o => new
        {
            o.OrderId, o.Status,
            Client = o.Device!.Client!.FullName, o.Device.Client.Phone,
            Device = o.Device.Brand + " " + o.Device.Model,
            Total = (o.Services.Sum(s => (decimal?)(s.Price * s.Quantity)) ?? 0) + (o.Parts.Sum(p => (decimal?)(p.UnitPrice * p.Quantity)) ?? 0),
            Paid = o.Payments.Sum(p => (decimal?)p.Amount) ?? 0,
        })
        .Where(x => x.Total - x.Paid > 0 && x.Total - x.Paid >= minDebt)
        .OrderByDescending(x => x.Total - x.Paid)
        .Select(x => new DebtorRow(x.OrderId, x.Client, x.Phone, x.Device, x.Status, x.Total, x.Paid, x.Total - x.Paid)));

    /// <summary>4. Запчастини із залишком нижче порогу та їх витрата в ремонтах.</summary>
    public Task<Report<LowStockRow>> LowStock(int threshold) => Run(db.Parts
        .Where(p => p.StockQty <= threshold)
        .Select(p => new
        {
            p.Article, p.Name, p.StockQty, p.Price,
            Used = db.OrderParts.Where(op => op.PartId == p.PartId).Sum(op => (int?)op.Quantity) ?? 0,
        })
        .OrderBy(x => x.StockQty).ThenByDescending(x => x.Used)
        .Select(x => new LowStockRow(x.Article, x.Name, x.StockQty, x.Used, x.Price)));

    /// <summary>5. Найпопулярніші послуги (з фільтром за типом пристрою), топ-N.</summary>
    public Task<Report<PopularServiceRow>> PopularServices(string? deviceType, int top) => Run(db.OrderServices
        .Where(s => deviceType == null || s.Order!.Device!.DeviceType == deviceType)
        .GroupBy(s => s.Service!.Name)
        .Select(g => new { Name = g.Key, Times = g.Sum(s => s.Quantity), Revenue = g.Sum(s => s.Price * s.Quantity), Avg = g.Average(s => s.Price) })
        .OrderByDescending(x => x.Times).ThenByDescending(x => x.Revenue)
        .Take(top)
        .Select(x => new PopularServiceRow(x.Name, x.Times, x.Revenue, x.Avg)));

    /// <summary>6. Статистика клієнтів: пристрої, замовлення, оплати, останнє звернення.</summary>
    public Task<Report<ClientStatRow>> ClientStats(int minOrders) => Run(db.Clients
        .Select(c => new
        {
            c.FullName, c.Phone,
            Devices = c.Devices.Count,
            Orders = c.Devices.SelectMany(d => d.Orders).Count(),
            Paid = c.Devices.SelectMany(d => d.Orders).SelectMany(o => o.Payments).Sum(p => (decimal?)p.Amount) ?? 0,
            Last = c.Devices.SelectMany(d => d.Orders).Max(o => (DateTime?)o.ReceivedAt),
        })
        .Where(x => x.Orders >= minOrders)
        .OrderByDescending(x => x.Paid).ThenBy(x => x.FullName)
        .Select(x => new ClientStatRow(x.FullName, x.Phone, x.Devices, x.Orders, x.Paid, x.Last)));

    /// <summary>7. Середня та максимальна тривалість ремонту за типами пристроїв (у годинах).</summary>
    public Task<Report<RepairTimeRow>> RepairTime() => Run(db.RepairOrders
        .Where(o => o.CompletedAt != null)
        .Select(o => new { o.Device!.DeviceType, Minutes = EF.Functions.DateDiffMinute(o.ReceivedAt, o.CompletedAt!.Value) })
        .GroupBy(x => x.DeviceType)
        .Select(g => new { Type = g.Key, Count = g.Count(), Avg = g.Average(x => (double)x.Minutes) / 60.0, Max = g.Max(x => x.Minutes) / 60.0 })
        .OrderByDescending(x => x.Avg)
        .Select(x => new RepairTimeRow(x.Type, x.Count, x.Avg, x.Max)));
}
