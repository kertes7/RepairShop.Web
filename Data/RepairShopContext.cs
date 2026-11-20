using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Models;

namespace RepairShop.Web.Data;

/// <summary>
/// Контекст EF Core. Фізична модель БД описана Fluent API:
/// ключі, унікальність, CHECK-обмеження, правила каскадного видалення та індекси.
/// </summary>
public class RepairShopContext(DbContextOptions<RepairShopContext> options) : DbContext(options)
{
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Master> Masters => Set<Master>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<RepairOrder> RepairOrders => Set<RepairOrder>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<OrderService> OrderServices => Set<OrderService>();
    public DbSet<OrderPart> OrderParts => Set<OrderPart>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Client>(e =>
        {
            e.ToTable("Clients", t => t.HasCheckConstraint("CK_Clients_Phone",
                "[Phone] LIKE '+380[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'"));
            e.Property(x => x.Phone).IsUnicode(false);
            e.Property(x => x.RegisteredAt).HasColumnType("date").HasDefaultValueSql("CAST(GETDATE() AS date)");
            e.HasIndex(x => x.Phone).IsUnique();
            // e-mail необов'язковий, але якщо вказаний — унікальний (фільтрований індекс)
            e.HasIndex(x => x.Email).IsUnique().HasFilter("[Email] IS NOT NULL");
            e.HasIndex(x => x.FullName);
        });

        b.Entity<Master>(e =>
        {
            e.ToTable("Masters", t =>
            {
                t.HasCheckConstraint("CK_Masters_Specialization", Dictionaries.InList("Specialization", Dictionaries.Specializations));
                t.HasCheckConstraint("CK_Masters_Commission", "[CommissionPct] BETWEEN 0 AND 50");
            });
            e.Property(x => x.Phone).IsUnicode(false);
            e.Property(x => x.HireDate).HasColumnType("date");
            e.Property(x => x.CommissionPct).HasDefaultValue(20m).ValueGeneratedNever();
            e.Property(x => x.IsActive).HasDefaultValue(true).ValueGeneratedNever();
            e.HasIndex(x => x.Phone).IsUnique();
        });

        b.Entity<Device>(e =>
        {
            e.ToTable("Devices", t => t.HasCheckConstraint("CK_Devices_Type", Dictionaries.InList("DeviceType", Dictionaries.DeviceTypes)));
            e.Property(x => x.SerialNumber).IsUnicode(false);
            e.HasIndex(x => x.SerialNumber).IsUnique();
            // клієнта з пристроями видалити не можна — спершу треба прибрати його пристрої
            e.HasOne(x => x.Client).WithMany(c => c.Devices).HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<RepairOrder>(e =>
        {
            e.ToTable("RepairOrders", t =>
            {
                t.HasCheckConstraint("CK_RepairOrders_Status", Dictionaries.InList("Status", Dictionaries.Statuses));
                t.HasCheckConstraint("CK_RepairOrders_Warranty", "[WarrantyDays] BETWEEN 0 AND 365");
                t.HasCheckConstraint("CK_RepairOrders_Dates", "[CompletedAt] IS NULL OR [CompletedAt] >= [ReceivedAt]");
            });
            e.HasKey(x => x.OrderId);
            e.Property(x => x.ReceivedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.Property(x => x.CompletedAt).HasColumnType("datetime2(0)");
            e.Property(x => x.Status).HasDefaultValue("прийнято").ValueGeneratedNever();
            e.Property(x => x.WarrantyDays).HasDefaultValue(30).ValueGeneratedNever();
            e.HasOne(x => x.Device).WithMany(d => d.Orders).HasForeignKey(x => x.DeviceId).OnDelete(DeleteBehavior.Restrict);
            // звільнення майстра не знищує історію: замовлення лишається без виконавця
            e.HasOne(x => x.Master).WithMany(m => m.Orders).HasForeignKey(x => x.MasterId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => new { x.Status, x.ReceivedAt });
        });

        b.Entity<Service>(e =>
        {
            e.ToTable("Services", t =>
            {
                t.HasCheckConstraint("CK_Services_Price", "[BasePrice] > 0");
                t.HasCheckConstraint("CK_Services_Duration", "[DurationMinutes] > 0");
            });
            e.HasIndex(x => x.Name).IsUnique();
        });

        b.Entity<Part>(e =>
        {
            e.ToTable("Parts", t =>
            {
                t.HasCheckConstraint("CK_Parts_Price", "[Price] >= 0");
                t.HasCheckConstraint("CK_Parts_Stock", "[StockQty] >= 0");
            });
            e.Property(x => x.Article).IsUnicode(false);
            e.HasIndex(x => x.Article).IsUnique();
        });

        b.Entity<OrderService>(e =>
        {
            e.ToTable("OrderServices", t =>
            {
                t.HasCheckConstraint("CK_OrderServices_Price", "[Price] >= 0");
                t.HasCheckConstraint("CK_OrderServices_Qty", "[Quantity] > 0");
            });
            e.Property(x => x.Quantity).HasDefaultValue(1).ValueGeneratedNever();
            e.HasIndex(x => new { x.OrderId, x.ServiceId }).IsUnique();
            e.HasOne(x => x.Order).WithMany(o => o.Services).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<OrderPart>(e =>
        {
            e.ToTable("OrderParts", t =>
            {
                t.HasCheckConstraint("CK_OrderParts_Qty", "[Quantity] > 0");
                t.HasCheckConstraint("CK_OrderParts_Price", "[UnitPrice] >= 0");
            });
            e.HasIndex(x => new { x.OrderId, x.PartId }).IsUnique();
            e.HasOne(x => x.Order).WithMany(o => o.Parts).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Part).WithMany().HasForeignKey(x => x.PartId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Payment>(e =>
        {
            e.ToTable("Payments", t =>
            {
                t.HasCheckConstraint("CK_Payments_Amount", "[Amount] > 0");
                t.HasCheckConstraint("CK_Payments_Method", Dictionaries.InList("Method", Dictionaries.PaymentMethods));
            });
            e.Property(x => x.PaidAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            // оплати — фінансова історія, тому замовлення з оплатами видаляти не можна
            e.HasOne(x => x.Order).WithMany(o => o.Payments).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
