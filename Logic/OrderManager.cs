using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Data;
using RepairShop.Web.Models;

namespace RepairShop.Web.Logic;

/// <summary>Результат бізнес-операції: успіх або текст помилки для користувача.</summary>
public record OpResult(bool Ok, string? Error = null)
{
    public static readonly OpResult Success = new(true);
    public static OpResult Fail(string error) => new(false, error);
}

/// <summary>Підсумки замовлення: вартість робіт, запчастин, сплачено, борг.</summary>
public record OrderTotals(decimal Works, decimal Parts, decimal Paid)
{
    public decimal Total => Works + Parts;
    public decimal Debt => Total - Paid;
}

/// <summary>
/// Бізнес-логіка роботи із замовленням: позиції, списання запчастин зі складу,
/// оплати та зміна статусу. Операції зі складом виконуються в транзакції.
/// </summary>
public class OrderManager(RepairShopContext db)
{
    public Task<RepairOrder?> LoadAsync(int id) => db.RepairOrders
        .Include(o => o.Device!).ThenInclude(d => d.Client)
        .Include(o => o.Master)
        .Include(o => o.Services).ThenInclude(s => s.Service)
        .Include(o => o.Parts).ThenInclude(p => p.Part)
        .Include(o => o.Payments)
        .AsSplitQuery()
        .FirstOrDefaultAsync(o => o.OrderId == id);

    public static OrderTotals Totals(RepairOrder o) => new(
        o.Services.Sum(s => s.Price * s.Quantity),
        o.Parts.Sum(p => p.UnitPrice * p.Quantity),
        o.Payments.Sum(p => p.Amount));

    static bool IsClosed(RepairOrder o) => o.Status is "видано" or "скасовано";

    public async Task<OpResult> AddServiceAsync(int orderId, int serviceId, int qty)
    {
        var order = await db.RepairOrders.Include(o => o.Services).FirstOrDefaultAsync(o => o.OrderId == orderId);
        var service = await db.Services.FindAsync(serviceId);
        if (order is null || service is null) return OpResult.Fail("Замовлення або послугу не знайдено.");
        if (IsClosed(order)) return OpResult.Fail("Замовлення закрите — додавати роботи не можна.");
        if (qty < 1) return OpResult.Fail("Кількість має бути не менше 1.");

        var existing = order.Services.FirstOrDefault(s => s.ServiceId == serviceId);
        if (existing is not null) existing.Quantity += qty;
        else order.Services.Add(new OrderService { ServiceId = serviceId, Price = service.BasePrice, Quantity = qty });
        await db.SaveChangesAsync();
        return OpResult.Success;
    }

    public async Task<OpResult> RemoveServiceAsync(int orderServiceId)
    {
        var line = await db.OrderServices.Include(s => s.Order).FirstOrDefaultAsync(s => s.OrderServiceId == orderServiceId);
        if (line is null) return OpResult.Fail("Позицію не знайдено.");
        if (IsClosed(line.Order!)) return OpResult.Fail("Замовлення закрите — змінювати роботи не можна.");
        db.OrderServices.Remove(line);
        await db.SaveChangesAsync();
        return OpResult.Success;
    }

    /// <summary>Додає запчастину до замовлення і списує її зі складу (атомарно).</summary>
    public async Task<OpResult> AddPartAsync(int orderId, int partId, int qty)
    {
        if (qty < 1) return OpResult.Fail("Кількість має бути не менше 1.");
        await using var tx = await db.Database.BeginTransactionAsync();

        var order = await db.RepairOrders.Include(o => o.Parts).FirstOrDefaultAsync(o => o.OrderId == orderId);
        var part = await db.Parts.FindAsync(partId);
        if (order is null || part is null) return OpResult.Fail("Замовлення або запчастину не знайдено.");
        if (IsClosed(order)) return OpResult.Fail("Замовлення закрите — додавати запчастини не можна.");
        if (part.StockQty < qty) return OpResult.Fail($"На складі лише {part.StockQty} шт. «{part.Name}».");

        part.StockQty -= qty;
        var existing = order.Parts.FirstOrDefault(p => p.PartId == partId);
        if (existing is not null) existing.Quantity += qty;
        else order.Parts.Add(new OrderPart { PartId = partId, Quantity = qty, UnitPrice = part.Price });

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return OpResult.Success;
    }

    /// <summary>Прибирає запчастину із замовлення та повертає її на склад.</summary>
    public async Task<OpResult> RemovePartAsync(int orderPartId)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var line = await db.OrderParts.Include(p => p.Order).Include(p => p.Part).FirstOrDefaultAsync(p => p.OrderPartId == orderPartId);
        if (line is null) return OpResult.Fail("Позицію не знайдено.");
        if (IsClosed(line.Order!)) return OpResult.Fail("Замовлення закрите — змінювати запчастини не можна.");
        line.Part!.StockQty += line.Quantity;
        db.OrderParts.Remove(line);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return OpResult.Success;
    }

    public async Task<OpResult> AddPaymentAsync(int orderId, decimal amount, string method)
    {
        var order = await LoadAsync(orderId);
        if (order is null) return OpResult.Fail("Замовлення не знайдено.");
        if (order.Status == "скасовано") return OpResult.Fail("Замовлення скасовано — оплата не приймається.");
        if (amount <= 0) return OpResult.Fail("Сума оплати має бути більшою за 0.");
        if (!Dictionaries.PaymentMethods.Contains(method)) return OpResult.Fail("Невідомий спосіб оплати.");

        var t = Totals(order);
        // до розрахунку вартості дозволяється передоплата; після — не більше за борг
        if (t.Total > 0 && amount > t.Debt)
            return OpResult.Fail($"Сума перевищує заборгованість ({t.Debt:N2} грн).");

        db.Payments.Add(new Payment { OrderId = orderId, Amount = amount, Method = method, PaidAt = DateTime.Now });
        await db.SaveChangesAsync();
        return OpResult.Success;
    }

    /// <summary>Видаляє замовлення без оплат; використані запчастини повертаються на склад.</summary>
    public async Task<OpResult> DeleteAsync(int orderId)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var order = await db.RepairOrders.Include(o => o.Parts).ThenInclude(p => p.Part)
            .Include(o => o.Payments).FirstOrDefaultAsync(o => o.OrderId == orderId);
        if (order is null) return OpResult.Fail("Замовлення не знайдено.");
        if (order.Payments.Count > 0)
            return OpResult.Fail("Замовлення має оплати — його можна лише скасувати, але не видалити.");
        foreach (var line in order.Parts) line.Part!.StockQty += line.Quantity;
        db.RepairOrders.Remove(order);   // позиції робіт і запчастин видаляються каскадно
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return OpResult.Success;
    }

    /// <summary>Змінює статус з перевіркою бізнес-правил.</summary>
    public async Task<OpResult> ChangeStatusAsync(int orderId, string status)
    {
        var order = await LoadAsync(orderId);
        if (order is null) return OpResult.Fail("Замовлення не знайдено.");
        if (!Dictionaries.Statuses.Contains(status)) return OpResult.Fail("Невідомий статус.");
        var error = ValidateStatus(order, status);
        if (error is not null) return OpResult.Fail(error);

        ApplyStatus(order, status);
        await db.SaveChangesAsync();
        return OpResult.Success;
    }

    /// <summary>Бізнес-правила переходу статусу (використовується і на сторінці редагування).</summary>
    public static string? ValidateStatus(RepairOrder order, string status)
    {
        if (status is "в роботі" or "готово" or "видано" && order.MasterId is null)
            return "Спочатку призначте майстра.";
        if (status == "видано" && Totals(order).Debt > 0)
            return $"Видати пристрій можна лише після повної оплати (борг {Totals(order).Debt:N2} грн).";
        return null;
    }

    public static void ApplyStatus(RepairOrder order, string status)
    {
        order.Status = status;
        if (Dictionaries.FinalStatuses.Contains(status))
            order.CompletedAt ??= DateTime.Now > order.ReceivedAt ? DateTime.Now : order.ReceivedAt;
        else if (status != "скасовано")
            order.CompletedAt = null;
    }
}
