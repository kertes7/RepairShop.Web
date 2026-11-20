using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Data;
using RepairShop.Web.Logic;
using RepairShop.Web.Models;

namespace RepairShop.Web.Pages.Devices;

public class EditModel(RepairShopContext db) : PageModel
{
    [BindProperty] public Device Item { get; set; } = new();
    public bool IsNew => Item.DeviceId == 0;
    public SelectList Clients { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int? id, int? clientId)
    {
        if (id is not null)
        {
            var found = await db.Devices.FindAsync(id);
            if (found is null) return NotFound();
            Item = found;
        }
        else if (clientId is not null) Item.ClientId = clientId.Value;
        await LoadListsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!Dictionaries.DeviceTypes.Contains(Item.DeviceType))
            ModelState.AddModelError("Item.DeviceType", "Оберіть тип зі списку");
        if (!ModelState.IsValid) { await LoadListsAsync(); return Page(); }
        db.Update(Item);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) { ModelState.AddModelError("", Ui.DbError(ex)); await LoadListsAsync(); return Page(); }
        TempData["Message"] = $"Пристрій «{Item.Brand} {Item.Model}» збережено.";
        return RedirectToPage("Index", new { clientId = Item.ClientId });
    }

    async Task LoadListsAsync() =>
        Clients = new SelectList(await db.Clients.OrderBy(c => c.FullName)
            .Select(c => new { c.ClientId, Name = c.FullName + " · " + c.Phone }).ToListAsync(), "ClientId", "Name", Item.ClientId);
}
