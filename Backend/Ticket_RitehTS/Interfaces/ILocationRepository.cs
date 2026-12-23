namespace Ticket_RitehTS.Interfaces;

public interface ILocationRepository
{
    Task<bool> ExistsAsync(Guid locationId, CancellationToken ct = default);
}
