using Identity_RitehTS.Entities;
using Identity_RitehTS.Interfaces;
using Infrastructure_RitehTS.Contracts.Interfaces;
using Infrastructure_RitehTS.Contracts.Tickets;
using Ticket_RitehTS.Entities;
using Ticket_RitehTS.Interfaces;

namespace Infrastructure_RitehTS.Services;

public sealed class TicketService(ITicketRepository tickets, IRoleRepository roles, TimeProvider timeProvider) : ITicketService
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
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        tickets.Add(ticket);
        await tickets.SaveChangesAsync(ct);

        var created = await tickets.GetByIdAsync(ticket.TicketId, ct);
        return ToDto(created!);
    }

    public async Task<AssignServicemanResult> AssignServicemanAsync(
        Guid leadId, Guid ticketId, AssignServicemanRequest request, CancellationToken ct = default)
    {
        var ticket = await tickets.GetByIdAsync(ticketId, ct);
        if (ticket is null)
            return AssignServicemanResult.Fail(AssignServicemanError.TicketNotFound);
        if (ticket.ResolvedAt is not null)
            return AssignServicemanResult.Fail(AssignServicemanError.TicketAlreadyResolved);

        var servicemanId = request.ServicemanId!.Value;
        var servicemanDepartements = await roles.GetDepartementIdsAsync(servicemanId, RoleType.Serviceman, ct);
        if (servicemanDepartements.Count == 0)
            return AssignServicemanResult.Fail(AssignServicemanError.ServicemanNotFound);

        // The lead may only assign servicemen from a departement they lead.
        var leadDepartements = await roles.GetDepartementIdsAsync(leadId, RoleType.DepartamentLead, ct);
        var departementId = servicemanDepartements.Intersect(leadDepartements).Cast<Guid?>().FirstOrDefault();
        if (departementId is null)
            return AssignServicemanResult.Fail(AssignServicemanError.ServicemanNotInYourDepartement);

        if (ticket.Resolves.Any(r => r.UserId == servicemanId))
            return AssignServicemanResult.Fail(AssignServicemanError.AlreadyAssigned);

        await tickets.AddResolveAsync(new Resolve
        {
            TicketId = ticketId,
            UserId = servicemanId,
            DepartementId = departementId.Value,
            Importance = request.Importance!.Value,
            State = ResolveState.NotFixed
        }, ct);

        var updated = await tickets.GetByIdAsync(ticketId, ct);
        return AssignServicemanResult.Success(ToDto(updated!));
    }

    public async Task<DeleteTicketResult> DeleteAsync(Guid leadId, Guid ticketId, CancellationToken ct = default)
    {
        var ticket = await tickets.GetByIdAsync(ticketId, ct);
        if (ticket is null)
            return DeleteTicketResult.TicketNotFound;
            
        var leadDepartements = await roles.GetDepartementIdsAsync(leadId, RoleType.DepartamentLead, ct);
        var ticketDepartements = ticket.Resolves.Select(r => r.DepartementId).Distinct().ToList();
        if (ticketDepartements.Count == 0 || !ticketDepartements.All(leadDepartements.Contains))
            return DeleteTicketResult.NotYourDepartement;

        return await tickets.DeleteAsync(ticketId, ct)
            ? DeleteTicketResult.Deleted
            : DeleteTicketResult.TicketNotFound;
    }

    public async Task<UpdateResolveStateResult> UpdateResolveStateAsync(
        Guid callerId, Guid ticketId, UpdateResolveStateRequest request, CancellationToken ct = default)
    {
        var ticket = await tickets.GetByIdAsync(ticketId, ct);
        if (ticket is null)
            return UpdateResolveStateResult.Fail(UpdateResolveStateError.TicketNotFound);

        // A lead may update Resolves in departements they lead (one serviceman's, or all of them);
        // a serviceman may only update their own Resolve.
        var leadDepartements = await roles.GetDepartementIdsAsync(callerId, RoleType.DepartamentLead, ct);
        var targets = leadDepartements.Count > 0
            ? ticket.Resolves.Where(r => leadDepartements.Contains(r.DepartementId)
                                         && (request.ServicemanId is null || r.UserId == request.ServicemanId))
            : ticket.Resolves.Where(r => r.UserId == callerId
                                         && (request.ServicemanId is null || request.ServicemanId == callerId));

        var resolveIds = targets.Select(r => r.ResolveId).ToList();
        if (resolveIds.Count == 0)
            return UpdateResolveStateResult.Fail(UpdateResolveStateError.NothingToUpdate);

        await tickets.UpdateResolveStatesAsync(ticketId, resolveIds, request.State!.Value, timeProvider.GetUtcNow().UtcDateTime, ct);

        var updated = await tickets.GetByIdAsync(ticketId, ct);
        return UpdateResolveStateResult.Success(ToDto(updated!));
    }

    private static TicketDto ToDto(Ticket t) =>
        new(
            t.TicketId,
            t.TicketName,
            t.TicketBody,
            t.CreatedAt,
            t.ResolvedAt,
            new TicketUserDto(t.User.UserId, t.User.Username),
            t.Resolves
                .Select(r => new ResolveDto(
                    r.ResolveId,
                    new TicketUserDto(r.Serviceman.User.UserId, r.Serviceman.User.Username),
                    r.Serviceman.Departement.DepartementId,
                    r.Serviceman.Departement.DepartementName,
                    r.Importance,
                    r.State))
                .ToList());
}
