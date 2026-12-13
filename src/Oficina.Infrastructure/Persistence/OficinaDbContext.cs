using Microsoft.EntityFrameworkCore;

namespace Oficina.Infrastructure.Persistence;

public class OficinaDbContext(DbContextOptions<OficinaDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OficinaDbContext).Assembly);
    }
}
