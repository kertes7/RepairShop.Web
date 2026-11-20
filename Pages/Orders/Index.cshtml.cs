using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Data;

namespace RepairShop.Web.Pages.Orders;

/// <summary>Журнал замовлень з розширеним пошуком (кілька фільтрів одночасно).</summary>
public class IndexModel(RepairShopContext db) : PageModel
{
    public record Row(int Id, DateTime ReceivedAt, DateTime? CompletedAt, string Client, string Phone, string Device,
        string? Master, string Issue, string Status, decimal Total, decimal Paid)
    {
        public decimal Debt => Total - Paid;
    }

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true)] public int? MasterId { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? To { get; set; }
    [BindProperty(SupportsGet = true)] public bool OnlyDebt { get; set; }
    [BindProperty(SupportsGet = true)] public bool OnlyOpen { get; set; }
    [BindProperty(SupportsGet = true)] public string Sort { get; set; } = "new";

    public List<Row> Rows { get; private set; } = new();
    public SelectList Masters { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        Masters = new SelectList(await db.Masters.OrderBy(m => m.FullName).ToListAsync(), "MasterId", "FullName", MasterId);

        var q = db.RepairOrders.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var s = Q.Trim();
            q = q.Where(o => o.Device!.Client!.FullName.Contains(s) || o.Device.Client.Phone.Contains(s)
                          || o.Device.Brand.Contains(s) || o.Device.Model.Contains(s)
                          || o.Device.SerialNumber.Contains(s) || o.IssueDescription.Contains(s));
        }
        if (!string.IsNullOrEmpty(Status)) q = q.Where(o => o.Status == Status);
        if (MasterId is not null) q = q.Where(o => o.MasterId == MasterId);
        if (From is not null) q = q.Where(o => o.ReceivedAt >= From);
        if (To is not null) q = q.Where(o => o.ReceivedAt < To.Value.AddDays(1));
        if (OnlyOpen) q = q.Where(o => o.Status != "видано" && o.Status != "скасовано");

        // проміжна анонімна проекція: по обчислюваних полях можна фільтрувати й сортувати на стороні SQL Server
        var rows = q.Select(o => new
        {
            o.OrderId, o.ReceivedAt, o.CompletedAt, o.IssueDescription, o.Status,
            Client = o.Device!.Client!.FullName, o.Device.Client.Phone,
            Device = o.Device.Brand + " " + o.Device.Model,
            Master = o.Master != null ? o.Master.FullName : null,
            Total = (o.Services.Sum(s => (decimal?)(s.Price * s.Quantity)) ?? 0) + (o.Parts.Sum(p => (decimal?)(p.UnitPrice * p.Quantity)) ?? 0),
            Paid = o.Payments.Sum(p => (decimal?)p.Amount) ?? 0,
        });

        if (OnlyDebt) rows = rows.Where(r => r.Total > r.Paid && r.Status != "скасовано");
        rows = Sort switch
        {
            "old" => rows.OrderBy(r => r.ReceivedAt),
            "sum" => rows.OrderByDescending(r => r.Total),
            "client" => rows.OrderBy(r => r.Client).ThenByDescending(r => r.ReceivedAt),
            _ => rows.OrderByDescending(r => r.ReceivedAt),
        };
        Rows = await rows.Select(r => new Row(r.OrderId, r.ReceivedAt, r.CompletedAt, r.Client, r.Phone, r.Device,
            r.Master, r.IssueDescription, r.Status, r.Total, r.Paid)).ToListAsync();
    }
}
