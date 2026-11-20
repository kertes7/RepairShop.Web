using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Data;
using RepairShop.Web.Logic;
using RepairShop.Web.Models;

namespace RepairShop.Web.Pages.Clients;

public class EditModel(RepairShopContext db) : PageModel
{
    [BindProperty] public Client Item { get; set; } = new();
    public bool IsNew => Item.ClientId == 0;

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is null) return Page();
        var found = await db.Clients.FindAsync(id);
        if (found is null) return NotFound();
        Item = found;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(Item.Email)) Item.Email = null;
        if (!ModelState.IsValid) return Page();
        db.Update(Item);   // для Id = 0 EF виконає INSERT, інакше — UPDATE
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) { ModelState.AddModelError("", Ui.DbError(ex)); return Page(); }
        TempData["Message"] = $"Клієнта «{Item.FullName}» збережено.";
        return RedirectToPage("Index");
    }
}
