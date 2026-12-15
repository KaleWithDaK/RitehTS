using Infrastructure_RitehTS.Persistence;
using Microsoft.EntityFrameworkCore;

namespace UnitTests_RitehTS.Repositories;

/// <summary>
/// A fresh EF Core in-memory database per test. Seeding and querying use separate contexts
/// so Include/navigation loading is exercised instead of the change tracker's fix-up.
/// </summary>
internal sealed class InMemoryDb
{
    private readonly DbContextOptions<AppDbContext> _options =
        new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

    public AppDbContext NewContext() => new(_options);

    public void Seed(Action<AppDbContext> seed)
    {
        using var db = NewContext();
        seed(db);
        db.SaveChanges();
    }
}
