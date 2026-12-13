using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Oficina.Domain.Users;

namespace Oficina.Infrastructure.Persistence;

public static class DevelopmentSeeder
{
    public static async Task SeedUsersAsync(OficinaDbContext db, IPasswordHasher<User> hasher, string password)
    {
        if (await db.Users.AnyAsync())
            return;

        User[] users =
        [
            new("Ana Atendente", "atendente@oficina.dev", Roles.Atendente),
            new("Marcos Mecânico", "mecanico@oficina.dev", Roles.Mecanico)
        ];

        foreach (var user in users)
            user.SetPasswordHash(hasher.HashPassword(user, password));

        db.Users.AddRange(users);
        await db.SaveChangesAsync();
    }
}
