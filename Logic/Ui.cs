using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace RepairShop.Web.Logic;

/// <summary>Допоміжні методи для сторінок: бейджі статусів, списки, тексти помилок БД.</summary>
public static class Ui
{
    public static string StatusClass(string status) => status switch
    {
        "прийнято" => "text-bg-secondary",
        "діагностика" => "text-bg-info",
        "в роботі" => "text-bg-primary",
        "очікує запчастини" => "text-bg-warning",
        "готово" => "text-bg-success",
        "видано" => "text-bg-dark",
        "скасовано" => "text-bg-danger",
        _ => "text-bg-light",
    };

    public static SelectList Select(IEnumerable<string> values, string? selected = null) => new(values, selected);

    public static string Money(decimal v) => v.ToString("N2") + " ₴";

    /// <summary>Перетворює помилку SQL Server на зрозуміле повідомлення.</summary>
    public static string DbError(DbUpdateException ex)
    {
        if (ex.InnerException is SqlException sql)
        {
            return sql.Number switch
            {
                2601 or 2627 => "Запис з таким унікальним значенням (телефон, e-mail, серійний номер, артикул чи назва) вже існує.",
                547 when sql.Message.Contains("DELETE") => "Неможливо видалити: на запис посилаються інші дані (пристрої, замовлення, оплати).",
                547 => "Порушено обмеження цілісності БД: " + sql.Message.Split('.')[0],
                _ => "Помилка бази даних: " + sql.Message,
            };
        }
        return "Помилка збереження: " + ex.Message;
    }
}
