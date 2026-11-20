using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Data;
using RepairShop.Web.Logic;
using RepairShop.Web.Models;

namespace RepairShop.Web.Pages.Catalog;

public class EditModel(RepairShopContext db) : PageModel
{
    [BindProperty] public Service Item { get; set; } = new();
    public bool IsNew => Item.ServiceId == 0;

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is null) return Page();
        var found = await db.Services.FindAsync(id);
        if (found is null) return NotFound();
        Item = found;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        db.Update(Item);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) { ModelState.AddModelError("", Ui.DbError(ex)); return Page(); }
        TempData["Message"] = $"Послугу «{Item.Name}» збережено. Нова ціна діє для нових робіт; у вже оформлених замовленнях ціна не змінюється.";
        return RedirectToPage("Index");
    }
}
