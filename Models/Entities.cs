using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RepairShop.Web.Models;

/// <summary>Клієнт майстерні.</summary>
public class Client
{
    public int ClientId { get; set; }

    [Display(Name = "ПІБ"), Required(ErrorMessage = "Вкажіть ПІБ"), StringLength(100)]
    public string FullName { get; set; } = "";

    [Display(Name = "Телефон"), Required(ErrorMessage = "Вкажіть телефон"), StringLength(13)]
    [RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Формат: +380XXXXXXXXX")]
    public string Phone { get; set; } = "";

    [Display(Name = "E-mail"), EmailAddress(ErrorMessage = "Некоректний e-mail"), StringLength(100)]
    public string? Email { get; set; }

    [Display(Name = "Дата реєстрації"), DataType(DataType.Date)]
    public DateTime RegisteredAt { get; set; } = DateTime.Today;

    public List<Device> Devices { get; set; } = new();
}

/// <summary>Майстер (виконавець ремонту).</summary>
public class Master
{
    public int MasterId { get; set; }

    [Display(Name = "ПІБ"), Required(ErrorMessage = "Вкажіть ПІБ"), StringLength(100)]
    public string FullName { get; set; } = "";

    [Display(Name = "Спеціалізація"), Required, StringLength(30)]
    public string Specialization { get; set; } = Dictionaries.Specializations[0];

    [Display(Name = "Телефон"), Required(ErrorMessage = "Вкажіть телефон"), StringLength(13)]
    [RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Формат: +380XXXXXXXXX")]
    public string Phone { get; set; } = "";

    [Display(Name = "Дата прийому"), DataType(DataType.Date)]
    public DateTime HireDate { get; set; } = DateTime.Today;

    [Display(Name = "Комісія, %"), Range(0, 50, ErrorMessage = "Від 0 до 50 %")]
    [Column(TypeName = "decimal(4,2)")]
    public decimal CommissionPct { get; set; } = 20;

    [Display(Name = "Працює")]
    public bool IsActive { get; set; } = true;

    public List<RepairOrder> Orders { get; set; } = new();
}

/// <summary>Пристрій клієнта, зданий у ремонт.</summary>
public class Device
{
    public int DeviceId { get; set; }

    [Display(Name = "Власник"), Range(1, int.MaxValue, ErrorMessage = "Оберіть клієнта")]
    public int ClientId { get; set; }
    public Client? Client { get; set; }

    [Display(Name = "Тип пристрою"), Required, StringLength(30)]
    public string DeviceType { get; set; } = Dictionaries.DeviceTypes[0];

    [Display(Name = "Бренд"), Required(ErrorMessage = "Вкажіть бренд"), StringLength(50)]
    public string Brand { get; set; } = "";

    [Display(Name = "Модель"), Required(ErrorMessage = "Вкажіть модель"), StringLength(50)]
    public string Model { get; set; } = "";

    [Display(Name = "Серійний номер"), Required(ErrorMessage = "Вкажіть серійний номер"), StringLength(40)]
    public string SerialNumber { get; set; } = "";

    public List<RepairOrder> Orders { get; set; } = new();

    [NotMapped] public string Title => $"{Brand} {Model} ({DeviceType}, s/n {SerialNumber})";
}

/// <summary>Замовлення на ремонт — центральна сутність предметної області.</summary>
public class RepairOrder
{
    public int OrderId { get; set; }

    [Display(Name = "Пристрій"), Range(1, int.MaxValue, ErrorMessage = "Оберіть пристрій")]
    public int DeviceId { get; set; }
    public Device? Device { get; set; }

    [Display(Name = "Майстер")]
    public int? MasterId { get; set; }
    public Master? Master { get; set; }

    [Display(Name = "Прийнято")]
    public DateTime ReceivedAt { get; set; } = DateTime.Now;

    [Display(Name = "Завершено")]
    public DateTime? CompletedAt { get; set; }

    [Display(Name = "Опис несправності"), Required(ErrorMessage = "Опишіть несправність"), StringLength(500)]
    public string IssueDescription { get; set; } = "";

    [Display(Name = "Статус"), Required, StringLength(20)]
    public string Status { get; set; } = Dictionaries.Statuses[0];

    [Display(Name = "Гарантія, днів"), Range(0, 365, ErrorMessage = "Від 0 до 365")]
    public int WarrantyDays { get; set; } = 30;

    public List<OrderService> Services { get; set; } = new();
    public List<OrderPart> Parts { get; set; } = new();
    public List<Payment> Payments { get; set; } = new();
}

/// <summary>Послуга з прайс-листа майстерні.</summary>
public class Service
{
    public int ServiceId { get; set; }

    [Display(Name = "Назва послуги"), Required(ErrorMessage = "Вкажіть назву"), StringLength(100)]
    public string Name { get; set; } = "";

    [Display(Name = "Базова ціна, грн"), Range(0.01, 1_000_000, ErrorMessage = "Ціна має бути > 0")]
    [Column(TypeName = "decimal(10,2)")]
    public decimal BasePrice { get; set; }

    [Display(Name = "Тривалість, хв"), Range(1, 10_000, ErrorMessage = "Тривалість має бути > 0")]
    public int DurationMinutes { get; set; } = 30;
}

/// <summary>Запчастина на складі.</summary>
public class Part
{
    public int PartId { get; set; }

    [Display(Name = "Назва"), Required(ErrorMessage = "Вкажіть назву"), StringLength(100)]
    public string Name { get; set; } = "";

    [Display(Name = "Артикул"), Required(ErrorMessage = "Вкажіть артикул"), StringLength(30)]
    public string Article { get; set; } = "";

    [Display(Name = "Ціна, грн"), Range(0, 1_000_000, ErrorMessage = "Ціна не може бути від'ємною")]
    [Column(TypeName = "decimal(10,2)")]
    public decimal Price { get; set; }

    [Display(Name = "Залишок, шт"), Range(0, 100_000, ErrorMessage = "Залишок не може бути від'ємним")]
    public int StockQty { get; set; }
}

/// <summary>Послуга, виконана в межах замовлення (асоціація M:N).</summary>
public class OrderService
{
    public int OrderServiceId { get; set; }
    public int OrderId { get; set; }
    public RepairOrder? Order { get; set; }
    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Price { get; set; }
    public int Quantity { get; set; } = 1;
}

/// <summary>Запчастина, використана в замовленні (асоціація M:N).</summary>
public class OrderPart
{
    public int OrderPartId { get; set; }
    public int OrderId { get; set; }
    public RepairOrder? Order { get; set; }
    public int PartId { get; set; }
    public Part? Part { get; set; }
    public int Quantity { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal UnitPrice { get; set; }
}

/// <summary>Оплата за замовленням.</summary>
public class Payment
{
    public int PaymentId { get; set; }
    public int OrderId { get; set; }
    public RepairOrder? Order { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Amount { get; set; }
    public DateTime PaidAt { get; set; } = DateTime.Now;

    [StringLength(10)]
    public string Method { get; set; } = Dictionaries.PaymentMethods[0];
}

/// <summary>Довідкові переліки значень (збігаються з CHECK-обмеженнями в БД).</summary>
public static class Dictionaries
{
    public static readonly string[] Specializations = { "смартфони", "ноутбуки", "побутова техніка", "телевізори" };
    public static readonly string[] DeviceTypes = { "смартфон", "ноутбук", "планшет", "телевізор", "пральна машина", "холодильник", "мікрохвильова піч" };
    public static readonly string[] Statuses = { "прийнято", "діагностика", "в роботі", "очікує запчастини", "готово", "видано", "скасовано" };
    public static readonly string[] PaymentMethods = { "готівка", "картка", "переказ" };

    /// <summary>Статуси, у яких замовлення вважається завершеним.</summary>
    public static readonly string[] FinalStatuses = { "готово", "видано" };

    public static string InList(string column, IEnumerable<string> values) =>
        $"[{column}] IN ({string.Join(", ", values.Select(v => $"N'{v}'"))})";
}
