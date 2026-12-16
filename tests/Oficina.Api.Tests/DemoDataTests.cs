using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Oficina.Domain.Appointments;
using Oficina.Domain.Customers;
using Oficina.Domain.ServiceOrders;
using Oficina.Domain.Users;
using Oficina.Domain.Vehicles;
using Oficina.Infrastructure.Persistence;

namespace Oficina.Api.Tests;

[Collection(ApiCollection.Name)]
public class DemoDataTests(OficinaApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Demo_data_fills_an_empty_database_once()
    {
        var connection = new NpgsqlConnectionStringBuilder(factory.DatabaseConnectionString) { Database = "oficina_demo" };
        var options = new DbContextOptionsBuilder<OficinaDbContext>()
            .UseNpgsql(connection.ConnectionString)
            .UseSnakeCaseNamingConvention()
            .Options;

        await using (var db = new OficinaDbContext(options))
        {
            await db.Database.MigrateAsync(Ct);
            await DemoDataSeeder.SeedAsync(db, Ct);
        }

        await using (var db = new OficinaDbContext(options))
        {
            await DemoDataSeeder.SeedAsync(db, Ct);

            Assert.Equal(10, await db.Customers.CountAsync(Ct));
            Assert.Equal(12, await db.Vehicles.CountAsync(Ct));
            Assert.Equal(34, await db.ServiceOrders.CountAsync(Ct));

            var statuses = await db.ServiceOrders.GroupBy(o => o.Status).Select(g => g.Key).ToListAsync(Ct);
            Assert.Equal(Enum.GetValues<ServiceOrderStatus>().Order(), statuses.Order());

            var done = await db.ServiceOrders.Where(o => o.Status == ServiceOrderStatus.Done).ToListAsync(Ct);
            Assert.All(done, o => Assert.True(o.StartedAt < o.FinishedAt && o.FinishedAt < DateTime.UtcNow));
            Assert.Contains(await db.Parts.ToListAsync(Ct), p => p.Stock <= 3);

            var appointments = await db.Appointments.ToListAsync(Ct);
            Assert.Equal(8, appointments.Count);
            Assert.All(appointments, a => Assert.True(a.Status == AppointmentStatus.Scheduled && a.StartsAt > DateTime.UtcNow));
        }
    }

    [Fact]
    public async Task Reset_puts_the_demo_back_and_keeps_the_logins()
    {
        var connection = new NpgsqlConnectionStringBuilder(factory.DatabaseConnectionString) { Database = "oficina_reset" };
        var options = new DbContextOptionsBuilder<OficinaDbContext>()
            .UseNpgsql(connection.ConnectionString)
            .UseSnakeCaseNamingConvention()
            .Options;

        string sku;
        int stock;
        await using (var db = new OficinaDbContext(options))
        {
            await db.Database.MigrateAsync(Ct);
            await DevelopmentSeeder.SeedUsersAsync(db, new PasswordHasher<User>(), OficinaApiFactory.Password);
            await DemoDataSeeder.SeedAsync(db, Ct);

            var visitor = new Customer("Cliente do Visitante", "52998224725", "11900000000", null);
            db.Customers.Add(visitor);
            db.Vehicles.Add(new Vehicle(visitor.Id, "ZZZ9Z99", "Fiat", "Uno", 2010));
            var part = await db.Parts.OrderBy(p => p.Sku).FirstAsync(Ct);
            (sku, stock) = (part.Sku, part.Stock);
            part.Restock(500);
            await db.SaveChangesAsync(Ct);
        }

        await using (var db = new OficinaDbContext(options))
        {
            await DemoDataSeeder.ResetAsync(db, Ct);
        }

        await using (var db = new OficinaDbContext(options))
        {
            Assert.False(await db.Customers.AnyAsync(c => c.Cpf == "52998224725", Ct));
            Assert.Equal(10, await db.Customers.CountAsync(Ct));
            Assert.Equal(12, await db.Vehicles.CountAsync(Ct));
            Assert.Equal(34, await db.ServiceOrders.CountAsync(Ct));
            Assert.Equal(8, await db.Appointments.CountAsync(Ct));
            Assert.Equal(stock, (await db.Parts.SingleAsync(p => p.Sku == sku, Ct)).Stock);
            Assert.Equal(2, await db.Users.CountAsync(Ct));

            var trail = await db.AuditEntries.ToListAsync(Ct);
            Assert.Equal(34, trail.Count(e => e.Description == OrderLog.Opened && e.UserName == "Ana Atendente"));
            var done = await db.ServiceOrders.Where(o => o.Status == ServiceOrderStatus.Done).Select(o => o.Id).ToListAsync(Ct);
            Assert.All(done, id => Assert.Contains(trail, e =>
                e.SubjectId == id && e.UserName == "Marcos Mecânico" && e.Description.StartsWith("Concluiu a OS (R$ ")));
        }
    }
}
