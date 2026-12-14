using Identity_RitehTS.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure_RitehTS.Persistence.Seed;

public static class DbSeeder
{
    public const string DefaultPassword = "Password123!";

    private sealed record SeedDepartement(string Name, string Email);

    private sealed record SeedUser(string Username, string Email, RoleType? Role = null, string? Departement = null);

    private static readonly SeedDepartement[] Departements =
    [
        new("IT Support", "it-support@ritehts.local"),
        new("Facilities", "facilities@ritehts.local"),
        new("Electrical", "electrical@ritehts.local")
    ];

    private static readonly SeedUser[] Users =
    [
        new("it_lead", "it.lead@ritehts.local", RoleType.DepartamentLead, "IT Support"),
        new("it_serviceman1", "it.serviceman1@ritehts.local", RoleType.Serviceman, "IT Support"),
        new("it_serviceman2", "it.serviceman2@ritehts.local", RoleType.Serviceman, "IT Support"),
        new("facilities_lead", "facilities.lead@ritehts.local", RoleType.DepartamentLead, "Facilities"),
        new("facilities_serviceman", "facilities.serviceman@ritehts.local", RoleType.Serviceman, "Facilities"),
        new("electrical_lead", "electrical.lead@ritehts.local", RoleType.DepartamentLead, "Electrical"),
        new("electrical_serviceman", "electrical.serviceman@ritehts.local", RoleType.Serviceman, "Electrical"),
        new("user1", "user1@ritehts.local"),
        new("user2", "user2@ritehts.local"),
        new("user3", "user3@ritehts.local")
    ];

    public static async Task MigrateAndSeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        await db.Database.MigrateAsync(ct);

        var departements = new Dictionary<string, Departement>();
        foreach (var seed in Departements)
        {
            var departement = await db.Departements.FirstOrDefaultAsync(d => d.DepartementName == seed.Name, ct);
            if (departement is null)
            {
                departement = new Departement { DepartementName = seed.Name, DepartementEmail = seed.Email };
                db.Departements.Add(departement);
            }
            departements[seed.Name] = departement;
        }

        foreach (var seed in Users)
        {
            var user = await db.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Email == seed.Email, ct);
            if (user is null)
            {
                user = new User { Email = seed.Email, Username = seed.Username, CreatedAt = DateTime.UtcNow };
                user.PasswordHash = hasher.HashPassword(user, DefaultPassword);
                db.Users.Add(user);
            }

            // Only DepartamentLeads and Servicemen get a Role row; regular users have none.
            if (seed.Role is not { } roleType)
                continue;

            var departement = departements[seed.Departement!];
            if (!user.Roles.Any(r => r.Departement == departement))
                user.Roles.Add(new Role { RoleType = roleType, Departement = departement });
        }

        await db.SaveChangesAsync(ct);
    }
}
