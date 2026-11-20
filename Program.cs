using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.Extensions.WebEncoders;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Data;
using RepairShop.Web.Logic;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
// кирилиця в HTML виводиться як є, без &#x...; -сутностей
builder.Services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
builder.Services.AddDbContext<RepairShopContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("RepairShop")));
builder.Services.AddScoped<OrderManager>();
builder.Services.AddScoped<ReportService>();

var app = builder.Build();

// застосування міграцій і початкове наповнення БД під час старту
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<RepairShopContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(db);
}

var uk = new CultureInfo("uk-UA");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(uk),
    SupportedCultures = [uk],
    SupportedUICultures = [uk],
});

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Error");

app.UseStaticFiles();
app.UseRouting();
app.MapRazorPages();
app.Run();
