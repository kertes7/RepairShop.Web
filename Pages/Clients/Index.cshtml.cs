using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Data;
using RepairShop.Web.Logic;

namespace RepairShop.Web.Pages.Clients;

public class IndexModel(RepairShopContext db) : PageModel
{
    public record Row(int Id, string FullName, string Phone, string? Email, DateTime RegisteredAt, int Devices, int Orders);

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string Sort { get; set; } = "name";
    public List<Row> Rows { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var q = db.Clients.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var s = Q.Trim();
            q = q.Where(c => c.FullName.Contains(s) || c.Phone.Contains(s) || (c.Email != null && c.Email.Contains(s)));
        }
        var rows = q.Select(c => new
        {
            c.ClientId, c.FullName, c.Phone, c.Email, c.RegisteredAt,
            Devices = c.Devices.Count, Orders = c.Devices.SelectMany(d => d.Orders).Count(),
        });
        rows = Sort switch
        {
            "date" => rows.OrderByDescending(r => r.RegisteredAt),
            "orders" => rows.OrderByDescending(r => r.Orders).ThenBy(r => r.FullName),
            _ => rows.OrderBy(r => r.FullName),
        };
        Rows = await rows.Select(r => new Row(r.ClientId, r.FullName, r.Phone, r.Email, r.RegisteredAt, r.Devices, r.Orders))
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var client = await db.Clients.FindAsync(id);
        if (client is null) return NotFound();
        try
        {
            db.Clients.Remove(client);
            await db.SaveChangesAsync();
            TempData["Message"] = $"Клієнта «{client.FullName}» видалено.";
        }
        catch (DbUpdateException ex) { TempData["Error"] = Ui.DbError(ex); }
        return RedirectToPage(new { Q, Sort });
    }
}
