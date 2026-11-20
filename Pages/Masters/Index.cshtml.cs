using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Data;
using RepairShop.Web.Logic;

namespace RepairShop.Web.Pages.Masters;

public class IndexModel(RepairShopContext db) : PageModel
{
    public record Row(int Id, string FullName, string Specialization, string Phone, DateTime HireDate, decimal CommissionPct, bool IsActive, int ActiveOrders, int TotalOrders);

    [BindProperty(SupportsGet = true)] public string? Spec { get; set; }
    [BindProperty(SupportsGet = true)] public bool OnlyActive { get; set; }
    public List<Row> Rows { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var q = db.Masters.AsNoTracking();
        if (!string.IsNullOrEmpty(Spec)) q = q.Where(m => m.Specialization == Spec);
        if (OnlyActive) q = q.Where(m => m.IsActive);
        Rows = await q.OrderBy(m => m.FullName)
            .Select(m => new Row(m.MasterId, m.FullName, m.Specialization, m.Phone, m.HireDate, m.CommissionPct, m.IsActive,
                m.Orders.Count(o => o.Status != "видано" && o.Status != "скасовано" && o.Status != "готово"),
                m.Orders.Count))
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var master = await db.Masters.FindAsync(id);
        if (master is null) return NotFound();
        try
        {
            db.Masters.Remove(master);   // ON DELETE SET NULL: замовлення лишаються без виконавця
            await db.SaveChangesAsync();
            TempData["Message"] = $"Майстра «{master.FullName}» видалено, його замовлення лишились без виконавця.";
        }
        catch (DbUpdateException ex) { TempData["Error"] = Ui.DbError(ex); }
        return RedirectToPage();
    }
}
