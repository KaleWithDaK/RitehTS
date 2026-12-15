using Infrastructure_RitehTS.Contracts.Interfaces;
using Infrastructure_RitehTS.Contracts.Tickets;
using Ticket_RitehTS.Entities;
using Ticket_RitehTS.Interfaces;

namespace Infrastructure_RitehTS.Services;

public sealed class TicketService(ITicketRepository tickets, TimeProvider timeProvider) : ITicketService
{
    public async Task<IReadOnlyList<TicketDto>> GetUnresolvedAsync(CancellationToken ct = default)
    {
        var unresolved = await tickets.GetUnresolvedAsync(ct);
        return unresolved.Select(ToDto).ToList();
    }

    public async Task<TicketDto> CreateAsync(Guid userId, CreateTicketRequest request, CancellationToken ct = default)
    {
        var ticket = new Ticket
        {
            UserId = userId,
            TicketName = request.TicketName.Trim(),
            TicketBody = request.TicketBody.Trim(),
            Importance = request.Importance!.Value,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        tickets.Add(ticket);
        await tickets.SaveChangesAsync(ct);

        var created = await tickets.GetByIdAsync(ticket.TicketId, ct);
        return ToDto(created!);
    }

    private static TicketDto ToDto(Ticket t) =>
        new(
            t.TicketId,
            t.TicketName,
            t.TicketBody,
            t.Importance,
            t.CreatedAt,
            new TicketUserDto(t.User.UserId, t.User.Username),
            t.Resolves
                .Select(r => new ResolveDto(
                    r.ResolveId,
                    new TicketUserDto(r.Serviceman.User.UserId, r.Serviceman.User.Username),
                    r.Serviceman.Departement.DepartementId,
                    r.Serviceman.Departement.DepartementName,
                    r.State))
                .ToList());
}
