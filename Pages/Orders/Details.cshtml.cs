using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Data;
using RepairShop.Web.Logic;
using RepairShop.Web.Models;

namespace RepairShop.Web.Pages.Orders;

/// <summary>Картка замовлення: роботи, запчастини, оплати, зміна статусу.</summary>
public class DetailsModel(RepairShopContext db, OrderManager manager) : PageModel
{
    public RepairOrder Order { get; private set; } = null!;
    public OrderTotals Totals { get; private set; } = null!;
    public SelectList ServiceList { get; private set; } = null!;
    public SelectList PartList { get; private set; } = null!;
    public bool IsClosed => Order.Status is "видано" or "скасовано";

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var order = await manager.LoadAsync(id);
        if (order is null) return NotFound();
        Order = order;
        Totals = OrderManager.Totals(order);
        ServiceList = new SelectList(await db.Services.OrderBy(s => s.Name)
            .Select(s => new { s.ServiceId, Name = s.Name + " — " + s.BasePrice + " грн" }).ToListAsync(), "ServiceId", "Name");
        PartList = new SelectList(await db.Parts.Where(p => p.StockQty > 0).OrderBy(p => p.Name)
            .Select(p => new { p.PartId, Name = p.Name + " — " + p.Price + " грн (залишок " + p.StockQty + ")" }).ToListAsync(), "PartId", "Name");
        return Page();
    }

    IActionResult Done(int id, OpResult r, string message)
    {
        if (r.Ok) TempData["Message"] = message; else TempData["Error"] = r.Error;
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostAddServiceAsync(int id, int serviceId, int qty = 1) =>
        Done(id, await manager.AddServiceAsync(id, serviceId, qty), "Роботу додано.");

    public async Task<IActionResult> OnPostRemoveServiceAsync(int id, int lineId) =>
        Done(id, await manager.RemoveServiceAsync(lineId), "Роботу прибрано.");

    public async Task<IActionResult> OnPostAddPartAsync(int id, int partId, int qty = 1) =>
        Done(id, await manager.AddPartAsync(id, partId, qty), "Запчастину додано та списано зі складу.");

    public async Task<IActionResult> OnPostRemovePartAsync(int id, int lineId) =>
        Done(id, await manager.RemovePartAsync(lineId), "Запчастину повернено на склад.");

    public async Task<IActionResult> OnPostPayAsync(int id, decimal amount, string method) =>
        Done(id, await manager.AddPaymentAsync(id, amount, method), $"Оплату {amount:N2} грн прийнято.");

    public async Task<IActionResult> OnPostStatusAsync(int id, string status) =>
        Done(id, await manager.ChangeStatusAsync(id, status), $"Статус змінено на «{status}».");

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var r = await manager.DeleteAsync(id);
        if (!r.Ok) { TempData["Error"] = r.Error; return RedirectToPage(new { id }); }
        TempData["Message"] = $"Замовлення №{id} видалено.";
        return RedirectToPage("Index");
    }
}
