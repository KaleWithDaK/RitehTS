using Identity_RitehTS.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ticket_RitehTS.Entities;

namespace Infrastructure_RitehTS.Persistence.Seed;

public static class DbSeeder
{
    public const string DefaultPassword = "Password123!";

    private sealed record SeedDepartement(string Name, string Email);

    private sealed record SeedUser(string Username, string Email, RoleType? Role = null, string? Departement = null, SystemRole? SystemRole = null);

    // Fixed ids, so requests in API_RitehTS.http work against any development database.
    private sealed record SeedCategory(string Id, string Name, string? ParentId = null, string? Departement = null);

    private sealed record SeedLocation(string Id, string Name);

    private sealed record SeedResolve(string Serviceman, Importance Importance, ResolveState State, decimal? EstimatedHours = null, decimal? HoursSpent = null);

    private sealed record SeedTicket(
        string Name,
        string Body,
        string CreatedBy,
        int CreatedHoursAgo,
        int? ResolvedHoursAgo,
        string CategoryId,
        string? LocationId,
        SeedResolve[] Resolves);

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
        new("user3", "user3@ritehts.local"),
        new("super_admin", "super.admin@ritehts.local", SystemRole: SystemRole.SuperAdmin),
        new("institution_head", "institution.head@ritehts.local", SystemRole: SystemRole.InstitutionHead)
    ];

    private const string Office = "c0000000-0000-0000-0000-000000000001";
    private const string ComputerLab = "c0000000-0000-0000-0000-000000000002";
    private const string LectureHall = "c0000000-0000-0000-0000-000000000003";
    private const string SharedSpaces = "c0000000-0000-0000-0000-000000000004";
    private const string LabHardware = "c0000000-0000-0000-0000-000000000022";
    private const string LabPower = "c0000000-0000-0000-0000-000000000023";
    private const string HallFurniture = "c0000000-0000-0000-0000-000000000032";
    private const string HallNetwork = "c0000000-0000-0000-0000-000000000033";
    private const string SharedPrinters = "c0000000-0000-0000-0000-000000000041";
    private const string SharedLighting = "c0000000-0000-0000-0000-000000000042";

    // Parents before their subcategories.
    private static readonly SeedCategory[] Categories =
    [
        new(Office, "Office"),
        new("c0000000-0000-0000-0000-000000000011", "Software problem", Office, "IT Support"),
        new("c0000000-0000-0000-0000-000000000012", "Hardware problem", Office, "IT Support"),
        new(ComputerLab, "Computer lab"),
        new("c0000000-0000-0000-0000-000000000021", "Software problem", ComputerLab, "IT Support"),
        new(LabHardware, "Hardware problem", ComputerLab, "IT Support"),
        new(LabPower, "Power supply", ComputerLab, "Electrical"),
        new(LectureHall, "Lecture hall"),
        new("c0000000-0000-0000-0000-000000000031", "Projector", LectureHall, "IT Support"),
        new(HallFurniture, "Furniture", LectureHall, "Facilities"),
        new(HallNetwork, "Network", LectureHall, "IT Support"),
        new(SharedSpaces, "Shared spaces"),
        new(SharedPrinters, "Printer", SharedSpaces, "IT Support"),
        new(SharedLighting, "Lighting", SharedSpaces, "Electrical"),
        new("c0000000-0000-0000-0000-000000000005", "Share portal and websites", Departement: "IT Support")
    ];

    private const string LectureHallA = "10000000-0000-0000-0000-000000000004";
    private const string Room204 = "10000000-0000-0000-0000-000000000005";
    private const string CorridorB = "10000000-0000-0000-0000-000000000006";
    private const string Library = "10000000-0000-0000-0000-000000000007";
    private const string Lab3 = "10000000-0000-0000-0000-000000000008";

    private static readonly SeedLocation[] Locations =
    [
        new("10000000-0000-0000-0000-000000000001", "I1"),
        new("10000000-0000-0000-0000-000000000002", "I3"),
        new("10000000-0000-0000-0000-000000000003", "P5"),
        new(LectureHallA, "Lecture hall A"),
        new(Room204, "Room 204"),
        new(CorridorB, "Corridor B"),
        new(Library, "Library"),
        new(Lab3, "Lab 3")
    ];

    private static readonly SeedTicket[] Tickets =
    [
        new("Wi-Fi down in lecture hall A",
            "No devices can connect to the Wi-Fi in lecture hall A since this morning. A lecture with 120 students starts at 10:00.",
            "user1", 3, null, HallNetwork, LectureHallA,
            [
                new("it_serviceman1", Importance.AsSoonAsPossible, ResolveState.NeedAssistance),
                new("it_serviceman2", Importance.AsSoonAsPossible, ResolveState.NeedAssistance)
            ]),
        new("Broken chair in room 204",
            "One of the chairs in the second row of room 204 has a cracked leg and is unsafe to sit on.",
            "user2", 30, null, HallFurniture, Room204,
            [new("facilities_serviceman", Importance.NotUrgent, ResolveState.NotFixed)]),
        new("Flickering lights in corridor B",
            "The ceiling lights near the stairs in corridor B keep flickering, which makes the corridor hard to walk through in the evening.",
            "user3", 8, null, SharedLighting, CorridorB,
            []),
        new("Printer jam in the library",
            "The main printer in the library jams on every print job.",
            "user1", 72, 48, SharedPrinters, Library,
            [new("it_serviceman1", Importance.NotUrgent, ResolveState.Fixed, EstimatedHours: 2, HoursSpent: 1.5m)]),
        new("Sparking power outlet in lab 3",
            "The power outlet next to the window in lab 3 sparked when a laptop charger was plugged in.",
            "user2", 50, 46, LabPower, Lab3,
            [new("electrical_serviceman", Importance.AsSoonAsPossible, ResolveState.Fixed, EstimatedHours: 1, HoursSpent: 3)])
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
                user = new User { Email = seed.Email, Username = seed.Username, CreatedAt = DateTime.UtcNow, SystemRole = seed.SystemRole };
                user.PasswordHash = hasher.HashPassword(user, DefaultPassword);
                db.Users.Add(user);
            }

            // Only DepartamentLeads and Servicemen get a Role row; other users have none.
            if (seed.Role is not { } roleType)
                continue;

            var departement = departements[seed.Departement!];
            if (!user.Roles.Any(r => r.Departement == departement))
                user.Roles.Add(new Role { RoleType = roleType, Departement = departement });
        }

        foreach (var seed in Categories)
        {
            var id = Guid.Parse(seed.Id);
            if (await db.Categories.AnyAsync(c => c.CategoryId == id, ct))
                continue;

            db.Categories.Add(new Category
            {
                CategoryId = id,
                CategoryName = seed.Name,
                ParentCategoryId = seed.ParentId is null ? null : Guid.Parse(seed.ParentId),
                Departement = seed.Departement is null ? null : departements[seed.Departement]
            });
        }

        foreach (var seed in Locations)
        {
            var id = Guid.Parse(seed.Id);
            if (!await db.Locations.AnyAsync(l => l.LocationId == id, ct))
                db.Locations.Add(new Location { LocationId = id, LocationName = seed.Name });
        }

        await db.SaveChangesAsync(ct);

        await SeedTicketsAsync(db, ct);
        await UpdateDepartementCountersAsync(db, ct);
    }

    private static async Task SeedTicketsAsync(AppDbContext db, CancellationToken ct)
    {
        var users = await db.Users.Include(u => u.Roles).ToDictionaryAsync(u => u.Username, ct);
        var categories = await db.Categories.ToDictionaryAsync(c => c.CategoryId, ct);
        var now = DateTime.UtcNow;

        foreach (var seed in Tickets)
        {
            if (await db.Tickets.AnyAsync(t => t.TicketName == seed.Name, ct))
                continue;

            var category = categories[Guid.Parse(seed.CategoryId)];
            var ticket = new Ticket
            {
                UserId = users[seed.CreatedBy].UserId,
                TicketName = seed.Name,
                TicketBody = seed.Body,
                CreatedAt = now.AddHours(-seed.CreatedHoursAgo),
                ResolvedAt = seed.ResolvedHoursAgo is { } hours ? now.AddHours(-hours) : null,
                CategoryId = category.CategoryId,
                DepartementId = category.DepartementId,
                LocationId = seed.LocationId is null ? null : Guid.Parse(seed.LocationId)
            };

            foreach (var resolve in seed.Resolves)
            {
                var serviceman = users[resolve.Serviceman].Roles.Single(r => r.RoleType == RoleType.Serviceman);
                ticket.Resolves.Add(new Resolve
                {
                    UserId = serviceman.UserId,
                    DepartementId = serviceman.DepartementId,
                    Importance = resolve.Importance,
                    State = resolve.State,
                    EstimatedHours = resolve.EstimatedHours,
                    HoursSpent = resolve.HoursSpent
                });
            }

            ticket.RefreshStatus(now);
            db.Tickets.Add(ticket);
        }

        await db.SaveChangesAsync(ct);
    }

    // A ticket counts towards every departement that has a Resolve row on it.
    private static async Task UpdateDepartementCountersAsync(AppDbContext db, CancellationToken ct)
    {
        foreach (var departement in await db.Departements.ToListAsync(ct))
        {
            var tickets = db.Tickets.Where(t => t.Resolves.Any(r => r.DepartementId == departement.DepartementId));
            departement.UnresolvedTicketAmount = await tickets.CountAsync(t => t.ResolvedAt == null, ct);
            departement.ResolvedTicketAmount = await tickets.CountAsync(t => t.ResolvedAt != null, ct);
        }

        await db.SaveChangesAsync(ct);
    }
}
