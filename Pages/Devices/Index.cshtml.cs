using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Data;
using RepairShop.Web.Logic;

namespace RepairShop.Web.Pages.Devices;

public class IndexModel(RepairShopContext db) : PageModel
{
    public record Row(int Id, string DeviceType, string Brand, string Model, string SerialNumber, int ClientId, string Client, int Orders, string? LastStatus);

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Type { get; set; }
    [BindProperty(SupportsGet = true)] public int? ClientId { get; set; }
    public string? ClientName { get; private set; }
    public List<Row> Rows { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var q = db.Devices.AsNoTracking();
        if (ClientId is not null)
        {
            q = q.Where(d => d.ClientId == ClientId);
            ClientName = await db.Clients.Where(c => c.ClientId == ClientId).Select(c => c.FullName).FirstOrDefaultAsync();
        }
        if (!string.IsNullOrEmpty(Type)) q = q.Where(d => d.DeviceType == Type);
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var s = Q.Trim();
            q = q.Where(d => d.Brand.Contains(s) || d.Model.Contains(s) || d.SerialNumber.Contains(s) || d.Client!.FullName.Contains(s));
        }
        Rows = await q.OrderBy(d => d.Brand).ThenBy(d => d.Model)
            .Select(d => new Row(d.DeviceId, d.DeviceType, d.Brand, d.Model, d.SerialNumber, d.ClientId, d.Client!.FullName,
                d.Orders.Count, d.Orders.OrderByDescending(o => o.ReceivedAt).Select(o => o.Status).FirstOrDefault()))
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var device = await db.Devices.FindAsync(id);
        if (device is null) return NotFound();
        try
        {
            db.Devices.Remove(device);
            await db.SaveChangesAsync();
            TempData["Message"] = $"Пристрій «{device.Brand} {device.Model}» видалено.";
        }
        catch (DbUpdateException ex) { TempData["Error"] = Ui.DbError(ex); }
        return RedirectToPage(new { Q, Type, ClientId });
    }
}
