namespace Infrastructure_RitehTS.Contracts.Tickets;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
