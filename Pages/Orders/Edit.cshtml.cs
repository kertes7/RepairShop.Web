using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Data;
using RepairShop.Web.Logic;
using RepairShop.Web.Models;

namespace RepairShop.Web.Pages.Orders;

/// <summary>Створення та редагування «шапки» замовлення.</summary>
public class EditModel(RepairShopContext db, OrderManager manager) : PageModel
{
    [BindProperty] public RepairOrder Item { get; set; } = new();
    public bool IsNew => Item.OrderId == 0;
    public SelectList Devices { get; private set; } = null!;
    public SelectList Masters { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int? id, int? deviceId)
    {
        if (id is not null)
        {
            var found = await db.RepairOrders.AsNoTracking().FirstOrDefaultAsync(o => o.OrderId == id);
            if (found is null) return NotFound();
            Item = found;
        }
        else if (deviceId is not null) Item.DeviceId = deviceId.Value;
        await LoadListsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) { await LoadListsAsync(); return Page(); }

        if (IsNew)
        {
            Item.ReceivedAt = DateTime.Now;
            Item.Status = Item.MasterId is null ? "прийнято" : "діагностика";
            db.RepairOrders.Add(Item);
            await db.SaveChangesAsync();
            TempData["Message"] = $"Замовлення №{Item.OrderId} прийнято. Додайте роботи та запчастини.";
            return RedirectToPage("Details", new { id = Item.OrderId });
        }

        var order = await manager.LoadAsync(Item.OrderId);
        if (order is null) return NotFound();
        order.DeviceId = Item.DeviceId;
        order.MasterId = Item.MasterId;
        order.IssueDescription = Item.IssueDescription;
        order.WarrantyDays = Item.WarrantyDays;
        if (order.Status != Item.Status)
        {
            var error = OrderManager.ValidateStatus(order, Item.Status);
            if (error is not null) { ModelState.AddModelError("Item.Status", error); await LoadListsAsync(); return Page(); }
            OrderManager.ApplyStatus(order, Item.Status);
        }
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) { ModelState.AddModelError("", Ui.DbError(ex)); await LoadListsAsync(); return Page(); }
        TempData["Message"] = $"Замовлення №{order.OrderId} збережено.";
        return RedirectToPage("Details", new { id = order.OrderId });
    }

    async Task LoadListsAsync()
    {
        Devices = new SelectList(await db.Devices.OrderBy(d => d.Client!.FullName)
            .Select(d => new { d.DeviceId, Name = d.Client!.FullName + " — " + d.Brand + " " + d.Model + " (" + d.SerialNumber + ")" })
            .ToListAsync(), "DeviceId", "Name", Item.DeviceId);
        Masters = new SelectList(await db.Masters.Where(m => m.IsActive || m.MasterId == Item.MasterId).OrderBy(m => m.FullName)
            .Select(m => new { m.MasterId, Name = m.FullName + " (" + m.Specialization + ")" })
            .ToListAsync(), "MasterId", "Name", Item.MasterId);
    }
}
