using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Data;

namespace RepairShop.Web.Pages;

/// <summary>Головна сторінка: ключові показники та замовлення, що потребують уваги.</summary>
public class IndexModel(RepairShopContext db) : PageModel
{
    public record StatusCount(string Status, int Count);
    public record Attention(int Id, string Client, string Device, string Status, DateTime ReceivedAt, string? Master);

    public int OpenOrders { get; private set; }
    public int ReadyOrders { get; private set; }
    public decimal MonthRevenue { get; private set; }
    public int LowStock { get; private set; }
    public List<StatusCount> ByStatus { get; private set; } = new();
    public List<Attention> NeedAttention { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        OpenOrders = await db.RepairOrders.CountAsync(o => o.Status != "видано" && o.Status != "скасовано" && o.Status != "готово");
        ReadyOrders = await db.RepairOrders.CountAsync(o => o.Status == "готово");
        MonthRevenue = await db.Payments.Where(p => p.PaidAt >= monthStart).SumAsync(p => (decimal?)p.Amount) ?? 0;
        LowStock = await db.Parts.CountAsync(p => p.StockQty <= 3);

        ByStatus = await db.RepairOrders.GroupBy(o => o.Status)
            .Select(g => new StatusCount(g.Key, g.Count())).ToListAsync();

        // без майстра, очікують запчастини або «висять» понад 3 доби
        var stale = DateTime.Now.AddDays(-3);
        NeedAttention = await db.RepairOrders
            .Where(o => o.Status != "видано" && o.Status != "скасовано" && o.Status != "готово")
            .Where(o => o.MasterId == null || o.Status == "очікує запчастини" || o.ReceivedAt < stale)
            .OrderBy(o => o.ReceivedAt)
            .Select(o => new Attention(o.OrderId, o.Device!.Client!.FullName, o.Device.Brand + " " + o.Device.Model,
                o.Status, o.ReceivedAt, o.Master != null ? o.Master.FullName : null))
            .ToListAsync();
    }
}
