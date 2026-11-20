using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Data;
using RepairShop.Web.Logic;

namespace RepairShop.Web.Pages.Catalog;

/// <summary>Прайс-лист послуг (сутність Service).</summary>
public class IndexModel(RepairShopContext db) : PageModel
{
    public record Row(int Id, string Name, decimal BasePrice, int DurationMinutes, int Used);

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public decimal? MaxPrice { get; set; }
    public List<Row> Rows { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var q = db.Services.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(Q)) q = q.Where(s => s.Name.Contains(Q.Trim()));
        if (MaxPrice is not null) q = q.Where(s => s.BasePrice <= MaxPrice);
        Rows = await q.OrderBy(s => s.Name)
            .Select(s => new Row(s.ServiceId, s.Name, s.BasePrice, s.DurationMinutes,
                db.OrderServices.Where(o => o.ServiceId == s.ServiceId).Sum(o => (int?)o.Quantity) ?? 0))
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var service = await db.Services.FindAsync(id);
        if (service is null) return NotFound();
        try
        {
            db.Services.Remove(service);
            await db.SaveChangesAsync();
            TempData["Message"] = $"Послугу «{service.Name}» видалено.";
        }
        catch (DbUpdateException ex) { TempData["Error"] = Ui.DbError(ex); }
        return RedirectToPage();
    }
}
