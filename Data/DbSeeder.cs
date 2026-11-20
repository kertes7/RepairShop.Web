using Microsoft.EntityFrameworkCore;
using RepairShop.Web.Models;

namespace RepairShop.Web.Data;

/// <summary>
/// Початкове наповнення БД тестовими даними (ті самі дані, що й у ПР 1.1, дати — осінь 2026 р.).
/// Виконується лише для порожньої БД.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(RepairShopContext db)
    {
        if (await db.Clients.AnyAsync()) return;

        var clients = new[]
        {
            C("Коваленко Олена Петрівна", "+380671234501", "olena.kovalenko@gmail.com", "2026-01-14"),
            C("Шевчук Андрій Миколайович", "+380502345602", "a.shevchuk@ukr.net", "2026-02-03"),
            C("Бондар Ірина Сергіївна", "+380933456703", null, "2026-03-21"),
            C("Мельник Тарас Іванович", "+380674567804", "taras.melnyk@gmail.com", "2026-04-09"),
            C("Кравченко Наталія Олегівна", "+380995678905", "n.kravchenko@i.ua", "2026-05-17"),
            C("Олійник Віктор Степанович", "+380636789006", null, "2026-06-02"),
            C("Ткаченко Марія Василівна", "+380687890107", "maria.tk@gmail.com", "2026-07-25"),
            C("Савчук Дмитро Романович", "+380978901208", "d.savchuk@outlook.com", "2026-08-30"),
            C("Лисенко Оксана Анатоліївна", "+380509012309", "oksana.lysenko@ukr.net", "2026-09-12"),
            C("Гончаренко Павло Юрійович", "+380661234510", null, "2026-10-04"),
        };

        var masters = new[]
        {
            M("Петренко Сергій Олександрович", "смартфони", "+380671110001", "2021-03-01", 25m, true),
            M("Мороз Олександр Віталійович", "ноутбуки", "+380671110002", "2022-06-15", 22.5m, true),
            M("Гаврилюк Богдан Іванович", "побутова техніка", "+380671110003", "2020-09-01", 20m, true),
            M("Руденко Ольга Миколаївна", "телевізори", "+380671110004", "2023-02-10", 20m, true),
            M("Кузьменко Ярослав Петрович", "смартфони", "+380671110005", "2024-11-01", 15m, false),
        };

        var devices = new[]
        {
            D(clients[0], "смартфон", "Apple", "iPhone 13", "F2LXK1Q8N1"),
            D(clients[0], "ноутбук", "Lenovo", "IdeaPad 5 14ALC05", "PF3A9KZT"),
            D(clients[1], "смартфон", "Samsung", "Galaxy S22", "R5CT21XYZ9A"),
            D(clients[2], "пральна машина", "Bosch", "WAN28263UA", "FD9912004561"),
            D(clients[3], "ноутбук", "ASUS", "VivoBook 15 X1504", "N4NRKD012345"),
            D(clients[4], "телевізор", "LG", "55UQ75006LF", "305MAZK8U112"),
            D(clients[5], "холодильник", "Samsung", "RB34T600FSA", "0BKR4FAR300112"),
            D(clients[6], "смартфон", "Xiaomi", "Redmi Note 12", "43110/52RD9087"),
            D(clients[7], "мікрохвильова піч", "Samsung", "MS23K3614AW", "Z9TH7WAN800215"),
            D(clients[8], "планшет", "Apple", "iPad 9", "DMPGK2X4Q1GC"),
            D(clients[9], "ноутбук", "HP", "Pavilion 15-eh3000", "5CD2481MZK"),
            D(clients[1], "телевізор", "Samsung", "UE43AU7100U", "0C7X3LDT904561"),
        };

        var services = new[]
        {
            S("Діагностика", 300, 30), S("Заміна дисплея смартфона", 800, 60), S("Заміна акумулятора", 500, 40),
            S("Чистка ноутбука від пилу", 700, 90), S("Заміна термопасти", 400, 30), S("Встановлення ОС та драйверів", 600, 120),
            S("Заміна підшипників пральної машини", 1500, 180), S("Ремонт плати живлення", 1200, 150),
            S("Заправка холодильника фреоном", 1800, 120), S("Заміна роз'єму зарядки", 450, 45),
        };

        var parts = new[]
        {
            P("Дисплей iPhone 13 (OLED)", "APL-13-OLED", 4200, 3), P("Акумулятор Samsung Galaxy S22", "SMS-S22-BAT", 950, 6),
            P("Дисплей Xiaomi Redmi Note 12", "XMI-RN12-LCD", 1850, 4), P("Термопаста Arctic MX-4 4 г", "ARC-MX4-4G", 320, 25),
            P("Підшипник SKF 6205 (комплект)", "SKF-6205-KIT", 780, 8), P("Сальник 37x66x9.5", "SEAL-37669", 260, 10),
            P("Фреон R600a 100 г", "FR-R600A-100", 450, 12), P("Блок живлення LG EAY65895", "LG-EAY65895", 2600, 2),
            P("Роз'єм USB-C для смартфонів", "USB-C-PORT-01", 150, 30), P("Магнетрон Samsung OM75P", "SMS-OM75P", 1350, 3),
            P("SSD Kingston NV2 500 ГБ", "KNG-NV2-500", 1650, 7), P("Кулер ноутбука ASUS X1504", "ASU-X1504-FAN", 690, 5),
        };

        // (пристрій, майстер, прийнято, завершено, опис, статус, гарантія)
        var orders = new[]
        {
            O(0, 0, "2026-09-02 10:15", "2026-09-03 17:40", "Розбитий екран після падіння", "видано", 90),
            O(2, 0, "2026-09-05 12:00", "2026-09-06 15:20", "Швидко розряджається акумулятор", "видано", 60),
            O(3, 2, "2026-09-10 09:30", "2026-09-12 18:00", "Сильний гул під час віджиму", "видано", 180),
            O(4, 1, "2026-09-15 14:10", "2026-09-16 13:00", "Перегрівається та вимикається", "видано", 30),
            O(5, 3, "2026-09-20 11:45", "2026-09-24 16:30", "Не вмикається, блимає індикатор", "видано", 90),
            O(6, 2, "2026-10-01 10:00", "2026-10-02 19:10", "Не охолоджує камеру", "видано", 120),
            O(7, 0, "2026-10-06 16:20", "2026-10-07 12:00", "Розбитий дисплей", "видано", 90),
            O(8, 2, "2026-10-11 13:35", "2026-10-13 11:00", "Не гріє, працює вентилятор", "готово", 90),
            O(1, 1, "2026-10-20 09:05", "2026-10-20 18:30", "Повільно працює, потрібна чистка", "видано", 30),
            O(9, 0, "2026-10-28 15:00", null, "Не заряджається", "очікує запчастини", 30),
            O(10, 1, "2026-11-03 10:40", null, "Не завантажується система, клацає накопичувач", "в роботі", 30),
            O(11, 3, "2026-11-08 17:15", null, "Немає зображення, звук є", "діагностика", 30),
            O(2, null, "2026-11-12 11:30", null, "Не працює роз'єм зарядки", "прийнято", 30),
            O(0, 0, "2026-11-14 09:50", null, "Не працює Face ID", "скасовано", 0),
            O(4, 1, "2026-11-15 12:25", null, "Шумить кулер", "діагностика", 30),
        };

        // послуги замовлень: (№ замовлення з 1, № послуги з 1)
        int[,] os = { {1,1},{1,2},{2,1},{2,3},{3,1},{3,7},{4,4},{4,5},{5,1},{5,8},{6,1},{6,9},{7,2},{8,1},{8,8},{9,4},{9,6},{10,1},{11,1},{11,6},{12,1},{15,1} };
        for (int i = 0; i < os.GetLength(0); i++)
        {
            var s = services[os[i, 1] - 1];
            orders[os[i, 0] - 1].Services.Add(new OrderService { Service = s, Price = s.BasePrice, Quantity = 1 });
        }

        // запчастини замовлень: (№ замовлення, № запчастини, кількість)
        int[,] op = { {1,1,1},{2,2,1},{3,5,1},{3,6,1},{4,4,1},{5,8,1},{6,7,2},{7,3,1},{8,10,1},{9,4,1},{11,11,1} };
        for (int i = 0; i < op.GetLength(0); i++)
        {
            var p = parts[op[i, 1] - 1];
            orders[op[i, 0] - 1].Parts.Add(new OrderPart { Part = p, Quantity = op[i, 2], UnitPrice = p.Price });
        }

        void Pay(int order, decimal amount, string at, string method) =>
            orders[order - 1].Payments.Add(new Payment { Amount = amount, PaidAt = DateTime.Parse(at), Method = method });
        Pay(1, 5300, "2026-09-03 17:45", "картка");
        Pay(2, 1750, "2026-09-06 15:25", "готівка");
        Pay(3, 2840, "2026-09-12 18:10", "переказ");
        Pay(4, 1420, "2026-09-16 13:05", "картка");
        Pay(5, 4100, "2026-09-24 16:40", "картка");
        Pay(6, 3000, "2026-10-02 19:15", "готівка");
        Pay(7, 2650, "2026-10-07 12:05", "картка");
        Pay(8, 1000, "2026-10-11 13:40", "готівка"); // передоплата при прийманні
        Pay(9, 1620, "2026-10-20 18:35", "картка");
        Pay(11, 1000, "2026-11-03 10:50", "картка");  // передоплата за SSD
        Pay(15, 300, "2026-11-15 12:30", "готівка");  // оплата діагностики

        db.AddRange(clients);
        db.AddRange(masters);
        db.AddRange(services);
        db.AddRange(parts);
        db.AddRange(orders);
        await db.SaveChangesAsync();

        // локальні фабрики
        static Client C(string n, string ph, string? em, string reg) =>
            new() { FullName = n, Phone = ph, Email = em, RegisteredAt = DateTime.Parse(reg) };
        static Master M(string n, string sp, string ph, string hire, decimal pct, bool active) =>
            new() { FullName = n, Specialization = sp, Phone = ph, HireDate = DateTime.Parse(hire), CommissionPct = pct, IsActive = active };
        static Device D(Client c, string type, string brand, string model, string sn) =>
            new() { Client = c, DeviceType = type, Brand = brand, Model = model, SerialNumber = sn };
        static Service S(string n, decimal price, int min) => new() { Name = n, BasePrice = price, DurationMinutes = min };
        static Part P(string n, string art, decimal price, int qty) => new() { Name = n, Article = art, Price = price, StockQty = qty };
        RepairOrder O(int dev, int? master, string rec, string? done, string issue, string status, int warranty) => new()
        {
            Device = devices[dev], Master = master is null ? null : masters[master.Value],
            ReceivedAt = DateTime.Parse(rec), CompletedAt = done is null ? null : DateTime.Parse(done),
            IssueDescription = issue, Status = status, WarrantyDays = warranty,
        };
    }
}
