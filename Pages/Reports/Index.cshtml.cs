using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RepairShop.Web.Logic;

namespace RepairShop.Web.Pages.Reports;

/// <summary>Інформаційно-пошукові запити з параметрами фільтрації.</summary>
public class IndexModel(ReportService reports) : PageModel
{
    public static readonly (string Key, string Title)[] All =
    {
        ("masters", "Завантаженість майстрів"),
        ("revenue", "Надходження по місяцях"),
        ("debtors", "Заборгованості"),
        ("stock", "Дефіцит запчастин"),
        ("services", "Популярні послуги"),
        ("clients", "Статистика клієнтів"),
        ("time", "Тривалість ремонту"),
    };

    [BindProperty(SupportsGet = true)] public string R { get; set; } = "masters";

    // параметри звітів
    [BindProperty(SupportsGet = true)] public DateTime From { get; set; } = new(DateTime.Today.Year, 1, 1);
    [BindProperty(SupportsGet = true)] public DateTime To { get; set; } = DateTime.Today;
    [BindProperty(SupportsGet = true)] public bool OnlyActive { get; set; }
    [BindProperty(SupportsGet = true)] public string? Method { get; set; }
    [BindProperty(SupportsGet = true)] public decimal MinDebt { get; set; }
    [BindProperty(SupportsGet = true)] public int Threshold { get; set; } = 5;
    [BindProperty(SupportsGet = true)] public string? DeviceType { get; set; }
    [BindProperty(SupportsGet = true)] public int Top { get; set; } = 5;
    [BindProperty(SupportsGet = true)] public int MinOrders { get; set; } = 1;

    public string Title => All.FirstOrDefault(a => a.Key == R).Title ?? All[0].Title;
    public object? Rows { get; private set; }
    public string Sql { get; private set; } = "";

    public async Task OnGetAsync()
    {
        switch (R)
        {
            case "revenue": Set(await reports.RevenueByMonth(string.IsNullOrEmpty(Method) ? null : Method)); break;
            case "debtors": Set(await reports.Debtors(MinDebt)); break;
            case "stock": Set(await reports.LowStock(Threshold)); break;
            case "services": Set(await reports.PopularServices(string.IsNullOrEmpty(DeviceType) ? null : DeviceType, Math.Clamp(Top, 1, 50))); break;
            case "clients": Set(await reports.ClientStats(MinOrders)); break;
            case "time": Set(await reports.RepairTime()); break;
            default: R = "masters"; Set(await reports.MasterLoad(From, To, OnlyActive)); break;
        }
    }

    void Set<T>(Report<T> r) { Rows = r.Rows; Sql = r.Sql; }

    public IReadOnlyList<T> RowsOf<T>() => (IReadOnlyList<T>)Rows!;
}
