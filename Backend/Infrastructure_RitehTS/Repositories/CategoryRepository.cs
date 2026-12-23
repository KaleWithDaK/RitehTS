using Infrastructure_RitehTS.Persistence;
using Microsoft.EntityFrameworkCore;
using Ticket_RitehTS.Entities;
using Ticket_RitehTS.Interfaces;

namespace Infrastructure_RitehTS.Repositories;

public sealed class CategoryRepository(AppDbContext db) : ICategoryRepository
{
    public Task<Category?> GetByIdAsync(Guid categoryId, CancellationToken ct = default) =>
        db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.CategoryId == categoryId, ct);
}
