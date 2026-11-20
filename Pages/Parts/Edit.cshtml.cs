using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Data;
using RepairShop.Web.Logic;
using RepairShop.Web.Models;

namespace RepairShop.Web.Pages.Parts;

public class EditModel(RepairShopContext db) : PageModel
{
    [BindProperty] public Part Item { get; set; } = new();
    public bool IsNew => Item.PartId == 0;

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is null) return Page();
        var found = await db.Parts.FindAsync(id);
        if (found is null) return NotFound();
        Item = found;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        Item.Article = Item.Article?.Trim().ToUpperInvariant() ?? "";
        if (!ModelState.IsValid) return Page();
        db.Update(Item);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) { ModelState.AddModelError("", Ui.DbError(ex)); return Page(); }
        TempData["Message"] = $"Запчастину «{Item.Name}» збережено.";
        return RedirectToPage("Index");
    }
}
