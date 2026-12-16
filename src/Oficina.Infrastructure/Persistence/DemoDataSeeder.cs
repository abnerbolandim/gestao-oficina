using Microsoft.EntityFrameworkCore;
using Oficina.Domain;
using Oficina.Domain.Appointments;
using Oficina.Domain.Audit;
using Oficina.Domain.Customers;
using Oficina.Domain.Parts;
using Oficina.Domain.ServiceOrders;
using Oficina.Domain.Users;
using Oficina.Domain.Vehicles;

namespace Oficina.Infrastructure.Persistence;

public static class DemoDataSeeder
{
    private sealed record Job(string Complaint, (string Description, decimal Price)[] Services, (string Sku, int Quantity)[] Parts);

    private static readonly (int Workday, int Vehicle, int Hour, int Minute, string Reason)[] Bookings =
    [
        (1, 1, 8, 30, "Revisão dos 60 mil km"),
        (1, 6, 8, 30, "Barulho na suspensão dianteira"),
        (1, 9, 14, 0, "Troca de óleo"),
        (2, 2, 9, 0, "Ar-condicionado não gela"),
        (2, 10, 15, 30, "Alinhamento e balanceamento"),
        (3, 7, 10, 30, "Luz da injeção acesa"),
        (4, 3, 8, 0, "Pastilha de freio chiando"),
        (5, 11, 11, 0, "Troca dos pneus dianteiros")
    ];

    private static readonly (string Name, string Cpf, string Phone, string? Email)[] Customers =
    [
        ("Maria Souza", "12345678062", "19991234567", "maria.souza@exemplo.com"),
        ("João Pereira", "98765432029", "19992345678", "joao.pereira@exemplo.com"),
        ("Ana Lima", "11144477735", "19993456789", null),
        ("Carlos Oliveira", "23456789173", "19994567890", "carlos.oliveira@exemplo.com"),
        ("Fernanda Costa", "34567891228", "19995678901", "fernanda.costa@exemplo.com"),
        ("Ricardo Alves", "45678912364", "19996789012", null),
        ("Juliana Rocha", "56789123482", "19997890123", "juliana.rocha@exemplo.com"),
        ("Pedro Martins", "67891234582", "19998901234", "pedro.martins@exemplo.com"),
        ("Patrícia Gomes", "78912345664", "19999012345", "patricia.gomes@exemplo.com"),
        ("Lucas Ferreira", "89123456728", "19990123456", null)
    ];

    private static readonly (int Owner, string Plate, string Brand, string Model, int Year)[] Vehicles =
    [
        (0, "BRA2E19", "Fiat", "Argo", 2021),
        (1, "QWE4R56", "Volkswagen", "Gol", 2018),
        (2, "RTY7U89", "Chevrolet", "Onix", 2022),
        (3, "FGH1J23", "Hyundai", "HB20", 2020),
        (3, "JKL4M56", "Toyota", "Hilux", 2019),
        (4, "ZXC7V89", "Renault", "Kwid", 2023),
        (5, "VBN2B34", "Honda", "Civic", 2017),
        (6, "MNB5N67", "Jeep", "Renegade", 2021),
        (7, "POI8O90", "Ford", "Ka", 2016),
        (8, "LKJ3K21", "Nissan", "Kicks", 2022),
        (9, "HGF6G54", "Fiat", "Strada", 2024),
        (9, "DSA9S87", "Volkswagen", "Polo", 2020)
    ];

    private static readonly (string Name, string Sku, decimal Price, int Stock)[] Parts =
    [
        ("Óleo 5W30 1L", "OLEO-5W30-1L", 42.90m, 80),
        ("Filtro de óleo", "FILTRO-OLEO", 35.50m, 30),
        ("Filtro de ar", "FILTRO-AR", 48.00m, 20),
        ("Pastilha de freio dianteira", "PAST-FREIO-D", 159.90m, 16),
        ("Disco de freio", "DISCO-FREIO", 219.00m, 10),
        ("Vela de ignição", "VELA-IGN", 29.90m, 40),
        ("Fluido de freio DOT4", "FLUIDO-DOT4", 39.90m, 12),
        ("Palheta do limpador", "PALHETA", 54.90m, 10),
        ("Lâmpada H4", "LAMP-H4", 32.00m, 3),
        ("Correia dentada", "CORREIA-DENT", 189.00m, 2),
        ("Bateria 60Ah", "BATERIA-60", 549.00m, 1),
        ("Amortecedor dianteiro", "AMORT-DIANT", 389.00m, 0)
    ];

    private static readonly Job[] Jobs =
    [
        new("Troca de óleo e revisão dos 10 mil km",
            [("Troca de óleo e filtro", 80m), ("Revisão geral", 120m)],
            [("OLEO-5W30-1L", 4), ("FILTRO-OLEO", 1), ("FILTRO-AR", 1)]),
        new("Barulho ao frear",
            [("Troca das pastilhas de freio", 140m)],
            [("PAST-FREIO-D", 1)]),
        new("Freio tremendo e pedal baixo",
            [("Troca de discos e pastilhas", 220m), ("Sangria do sistema de freio", 90m)],
            [("DISCO-FREIO", 2), ("PAST-FREIO-D", 1), ("FLUIDO-DOT4", 1)]),
        new("Motor falhando na partida",
            [("Troca das velas", 90m), ("Diagnóstico eletrônico", 150m)],
            [("VELA-IGN", 4)]),
        new("Troca de óleo",
            [("Troca de óleo e filtro", 80m)],
            [("OLEO-5W30-1L", 4), ("FILTRO-OLEO", 1)]),
        new("Limpador de para-brisa riscando o vidro",
            [("Troca das palhetas", 30m)],
            [("PALHETA", 2)]),
        new("Ar-condicionado sem gelar",
            [("Higienização do ar-condicionado", 180m), ("Recarga de gás", 250m)],
            []),
        new("Carro puxando para a direita",
            [("Alinhamento e balanceamento", 120m)],
            [])
    ];

    public static async Task ResetAsync(OficinaDbContext db, CancellationToken ct = default)
    {
        var tables = db.Model.GetEntityTypes()
            .Where(t => t.ClrType != typeof(User))
            .Select(t => t.GetTableName())
            .OfType<string>()
            .Distinct()
            .Select(name => "\"" + name + "\"");
        var truncate = "TRUNCATE TABLE " + string.Join(", ", tables) + " CASCADE";

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync(truncate, ct);
        db.ChangeTracker.Clear();
        await SeedAsync(db, ct);
        await transaction.CommitAsync(ct);
    }

    public static async Task SeedAsync(OficinaDbContext db, CancellationToken ct = default)
    {
        if (await db.Customers.AnyAsync(ct))
            return;

        var now = DateTime.UtcNow;

        var customers = Customers.Select(c => new Customer(c.Name, c.Cpf, c.Phone, c.Email)).ToList();
        var vehicles = Vehicles.Select(v => new Vehicle(customers[v.Owner].Id, v.Plate, v.Brand, v.Model, v.Year)).ToList();
        var parts = Parts.Select(p => new Part(p.Name, p.Sku, p.Price, p.Stock)).ToList();

        db.Customers.AddRange(customers);
        db.Vehicles.AddRange(vehicles);
        db.Parts.AddRange(parts);
        foreach (var entity in customers.Cast<Entity>().Concat(vehicles).Concat(parts))
            Backdate(db, entity, nameof(Entity.CreatedAt), now.AddDays(-60));
        await db.SaveChangesAsync(ct);

        var desk = await db.Users.FirstOrDefaultAsync(u => u.Role == Roles.Atendente, ct);
        var mechanic = await db.Users.FirstOrDefaultAsync(u => u.Role == Roles.Mecanico, ct);

        void Log(User? who, ServiceOrder order, string description, DateTime at)
        {
            if (who is not null)
                db.AuditEntries.Add(new AuditEntry(order.Id, who.Id, who.Name, description, at));
        }

        const int orders = 34;
        for (var i = 0; i < orders; i++)
        {
            var job = Jobs[i % Jobs.Length];
            var vehicle = vehicles[(i * 5) % vehicles.Count];
            var opened = now.Date.AddDays(-Math.Round((orders - i) * 1.6)).AddHours(11 + i % 6).AddMinutes(i * 7 % 60);
            var order = new ServiceOrder(vehicle.Id, job.Complaint);
            db.ServiceOrders.Add(order);
            Backdate(db, order, nameof(Entity.CreatedAt), opened);
            Log(desk, order, OrderLog.Opened, opened);

            var fromEnd = orders - i;
            if (fromEnd is 1 or 3 or 6)
            {
                await db.SaveChangesAsync(ct);
                continue;
            }

            var cancelled = i is 5 or 17;
            if (!cancelled)
                Log(mechanic, order, OrderLog.Started, opened.AddHours(1));

            var step = opened.AddHours(1);
            foreach (var (description, price) in job.Services)
            {
                var item = order.AddService(description, price);
                db.Add(item);
                Log(mechanic, order, OrderLog.ServiceAdded(item), step = step.AddMinutes(12));
            }
            foreach (var (sku, quantity) in job.Parts)
            {
                var item = order.AddPart(parts.Single(p => p.Sku == sku), quantity);
                db.Add(item);
                Log(mechanic, order, OrderLog.PartUsed(item), step = step.AddMinutes(12));
            }

            if (cancelled)
            {
                order.Cancel(parts);
                Backdate(db, order, nameof(ServiceOrder.FinishedAt), opened.AddHours(2));
                Log(desk, order, OrderLog.Cancelled, opened.AddHours(2));
            }
            else
            {
                order.Start();
                Backdate(db, order, nameof(ServiceOrder.StartedAt), opened.AddHours(1));
                if (fromEnd is not (2 or 5 or 9))
                {
                    order.Complete();
                    Backdate(db, order, nameof(ServiceOrder.FinishedAt), opened.AddHours(5));
                    Log(mechanic, order, OrderLog.Completed(order), opened.AddHours(5));
                }
            }

            await db.SaveChangesAsync(ct);
        }

        foreach (var booking in Bookings)
        {
            var day = Workday(ShopHours.Today(now), booking.Workday);
            var time = new TimeOnly(booking.Hour, booking.Minute);
            db.Appointments.Add(new Appointment(vehicles[booking.Vehicle].Id, day, time, booking.Reason, now));
        }
        await db.SaveChangesAsync(ct);
    }

    private static DateOnly Workday(DateOnly today, int ahead)
    {
        var day = today;
        while (ahead > 0)
        {
            day = day.AddDays(1);
            if (day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
                ahead--;
        }
        return day;
    }

    private static void Backdate(OficinaDbContext db, Entity entity, string property, DateTime value) =>
        db.Entry(entity).Property(property).CurrentValue = value;
}
