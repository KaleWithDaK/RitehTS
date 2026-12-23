using Identity_RitehTS.Entities;
using Microsoft.EntityFrameworkCore;
using Ticket_RitehTS.Entities;

namespace Infrastructure_RitehTS.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Departement> Departements => Set<Departement>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Resolve> Resolves => Set<Resolve>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Location> Locations => Set<Location>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
