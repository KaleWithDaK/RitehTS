using Ticket_RitehTS.Entities;

namespace Ticket_RitehTS.Interfaces;

public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(Guid categoryId, CancellationToken ct = default);
}
