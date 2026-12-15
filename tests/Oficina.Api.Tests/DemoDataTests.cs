using Microsoft.EntityFrameworkCore;
using Npgsql;
using Oficina.Domain.Appointments;
using Oficina.Domain.ServiceOrders;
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
}
