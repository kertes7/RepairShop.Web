using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Data;
using RepairShop.Web.Logic;
using RepairShop.Web.Models;

namespace RepairShop.Web.Pages.Masters;

public class EditModel(RepairShopContext db) : PageModel
{
    [BindProperty] public Master Item { get; set; } = new();
    public bool IsNew => Item.MasterId == 0;

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is null) return Page();
        var found = await db.Masters.FindAsync(id);
        if (found is null) return NotFound();
        Item = found;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!Dictionaries.Specializations.Contains(Item.Specialization))
            ModelState.AddModelError("Item.Specialization", "Оберіть спеціалізацію зі списку");
        if (Item.HireDate > DateTime.Today)
            ModelState.AddModelError("Item.HireDate", "Дата прийому не може бути в майбутньому");
        if (!ModelState.IsValid) return Page();
        db.Update(Item);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) { ModelState.AddModelError("", Ui.DbError(ex)); return Page(); }
        TempData["Message"] = $"Майстра «{Item.FullName}» збережено.";
        return RedirectToPage("Index");
    }
}
