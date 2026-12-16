using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Oficina.Domain;
using Oficina.Domain.Appointments;
using Oficina.Domain.Customers;
using Oficina.Domain.Parts;
using Oficina.Domain.ServiceOrders;
using Oficina.Domain.Vehicles;

namespace Oficina.Infrastructure.Persistence;

public sealed class DemoLimitInterceptor(int maxRecords) : SaveChangesInterceptor
{
    public const string Setting = "Demo:MaxRecords";

    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

    private static readonly Dictionary<Type, Table> Tables = new[]
    {
        Table.Of<Customer>("clientes"),
        Table.Of<Vehicle>("veículos"),
        Table.Of<Part>("peças"),
        Table.Of<ServiceOrder>("ordens de serviço"),
        Table.Of<Appointment>("agendamentos")
    }.ToDictionary(table => table.Type);

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context is { } db)
            foreach (var (table, adding) in Adding(db))
                Ensure(table, table.Count(db), adding);
        return result;
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is { } db)
            foreach (var (table, adding) in Adding(db))
                Ensure(table, await table.CountAsync(db, cancellationToken), adding);
        return result;
    }

    private void Ensure(Table table, int stored, int adding)
    {
        if (stored + adding > maxRecords)
            throw new DomainException(
                $"A demonstração chegou ao limite de {maxRecords.ToString("N0", Brazil)} {table.Name}. " +
                "Ela volta ao normal sozinha quando o servidor reinicia.");
    }

    private static IEnumerable<(Table Table, int Adding)> Adding(DbContext db) =>
        db.ChangeTracker.Entries()
            .Where(entry => entry.State == EntityState.Added && Tables.ContainsKey(entry.Entity.GetType()))
            .GroupBy(entry => entry.Entity.GetType())
            .Select(group => (Tables[group.Key], group.Count()))
            .ToList();

    private sealed record Table(
        Type Type,
        string Name,
        Func<DbContext, int> Count,
        Func<DbContext, CancellationToken, Task<int>> CountAsync)
    {
        public static Table Of<T>(string name) where T : class => new(
            typeof(T),
            name,
            db => db.Set<T>().Count(),
            (db, ct) => db.Set<T>().CountAsync(ct));
    }
}
