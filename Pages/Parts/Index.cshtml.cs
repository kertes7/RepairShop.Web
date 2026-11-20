using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Data;
using RepairShop.Web.Logic;

namespace RepairShop.Web.Pages.Parts;

/// <summary>Склад запчастин (сутність Part).</summary>
public class IndexModel(RepairShopContext db) : PageModel
{
    public record Row(int Id, string Article, string Name, decimal Price, int StockQty, decimal StockValue);

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public bool LowOnly { get; set; }
    public const int LowStockThreshold = 3;
    public List<Row> Rows { get; private set; } = new();
    public decimal TotalValue => Rows.Sum(r => r.StockValue);

    public async Task OnGetAsync()
    {
        var q = db.Parts.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(Q)) q = q.Where(p => p.Name.Contains(Q.Trim()) || p.Article.Contains(Q.Trim()));
        if (LowOnly) q = q.Where(p => p.StockQty <= LowStockThreshold);
        Rows = await q.OrderBy(p => p.Name)
            .Select(p => new Row(p.PartId, p.Article, p.Name, p.Price, p.StockQty, p.Price * p.StockQty))
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var part = await db.Parts.FindAsync(id);
        if (part is null) return NotFound();
        try
        {
            db.Parts.Remove(part);
            await db.SaveChangesAsync();
            TempData["Message"] = $"Запчастину «{part.Name}» видалено.";
        }
        catch (DbUpdateException ex) { TempData["Error"] = Ui.DbError(ex); }
        return RedirectToPage();
    }
}
