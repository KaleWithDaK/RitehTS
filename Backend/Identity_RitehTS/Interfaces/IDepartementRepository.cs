namespace Identity_RitehTS.Interfaces;

public interface IDepartementRepository
{
    Task<bool> ExistsAsync(Guid departementId, CancellationToken ct = default);
}
