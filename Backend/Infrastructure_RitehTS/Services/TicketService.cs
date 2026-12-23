using Identity_RitehTS.Entities;
using Identity_RitehTS.Interfaces;
using Infrastructure_RitehTS.Contracts.Interfaces;
using Infrastructure_RitehTS.Contracts.Tickets;
using Ticket_RitehTS.Entities;
using Ticket_RitehTS.Interfaces;

namespace Infrastructure_RitehTS.Services;

public sealed class TicketService(
    ITicketRepository tickets,
    ICategoryRepository categories,
    ILocationRepository locations,
    IRoleRepository roles,
    IUserRepository users,
    IDepartementRepository departements,
    TimeProvider timeProvider) : ITicketService
{
    public async Task<PagedResult<TicketDto>> GetTicketsAsync(
        Guid callerId, GetTicketsRequest request, CancellationToken ct = default)
    {
        var scope = await GetScopeAsync(callerId, ct);
        var filter = new TicketFilter(request.Status ?? [], request.CategoryId, request.Page, request.PageSize);

        var page = await tickets.GetPageAsync(scope, filter, ct);
        return new PagedResult<TicketDto>(page.Items.Select(ToDto).ToList(), request.Page, request.PageSize, page.TotalCount);
    }

    public async Task<CreateTicketResult> CreateAsync(Guid userId, CreateTicketRequest request, CancellationToken ct = default)
    {
        Guid departementId;
        if (request.CategoryId is { } categoryId)
        {
            var category = await categories.GetByIdAsync(categoryId, ct);
            if (category is null)
                return CreateTicketResult.Fail(CreateTicketError.CategoryNotFound);
            if (category.DepartementId is null)
                return CreateTicketResult.Fail(CreateTicketError.CategoryIsGroup);
            departementId = category.DepartementId.Value;
        }
        else
        {
            departementId = request.DepartementId!.Value;
            if (!await departements.ExistsAsync(departementId, ct))
                return CreateTicketResult.Fail(CreateTicketError.DepartementNotFound);
        }

        if (request.LocationId is { } locationId && !await locations.ExistsAsync(locationId, ct))
            return CreateTicketResult.Fail(CreateTicketError.LocationNotFound);

        if (request.ParentTicketId is { } parentId && !await tickets.IsVisibleAsync(parentId, await GetScopeAsync(userId, ct), ct))
            return CreateTicketResult.Fail(CreateTicketError.ParentTicketNotFound);

        if (request.ReportedByUserId is { } reporterId)
        {
            var leadDepartements = await roles.GetDepartementIdsAsync(userId, RoleType.DepartamentLead, ct);
            if (leadDepartements.Count == 0)
                return CreateTicketResult.Fail(CreateTicketError.OnlyLeadsReportForOthers);
            if (!await users.IsActiveAsync(reporterId, ct))
                return CreateTicketResult.Fail(CreateTicketError.ReporterNotFound);
        }

        var ticket = new Ticket
        {
            UserId = userId,
            TicketName = request.TicketName.Trim(),
            TicketBody = request.TicketBody.Trim(),
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
            Status = TicketStatus.Open,
            DepartementId = departementId,
            CategoryId = request.CategoryId,
            LocationId = request.LocationId,
            ParentTicketId = request.ParentTicketId,
            ReportedByUserId = request.ReportedByUserId
        };

        tickets.Add(ticket);
        await tickets.SaveChangesAsync(ct);

        var created = await tickets.GetByIdAsync(ticket.TicketId, ct);
        return CreateTicketResult.Success(ToDto(created!));
    }

    public async Task<AssignServicemanResult> AssignServicemanAsync(
        Guid leadId, Guid ticketId, AssignServicemanRequest request, CancellationToken ct = default)
    {
        var ticket = await tickets.GetByIdAsync(ticketId, ct);
        if (ticket is null)
            return AssignServicemanResult.Fail(AssignServicemanError.TicketNotFound);
        if (ticket.ResolvedAt is not null)
            return AssignServicemanResult.Fail(AssignServicemanError.TicketAlreadyResolved);

        var now = timeProvider.GetUtcNow();
        if (request.Deadline <= now)
            return AssignServicemanResult.Fail(AssignServicemanError.DeadlineInPast);

        // Everyone has to come from the ticket's departement, or from one the lead leads if the ticket has none yet.
        var candidates = await roles.GetDepartementIdsAsync(leadId, RoleType.DepartamentLead, ct);
        if (ticket.DepartementId is { } ticketDepartement)
            candidates = candidates.Where(id => id == ticketDepartement).ToList();
        if (candidates.Count == 0)
            return AssignServicemanResult.Fail(AssignServicemanError.NotYourDepartement);

        var servicemanIds = request.ServicemanIds!.Distinct().ToList();
        foreach (var servicemanId in servicemanIds)
        {
            var servicemanDepartements = await roles.GetDepartementIdsAsync(servicemanId, RoleType.Serviceman, ct);
            if (servicemanDepartements.Count == 0)
                return AssignServicemanResult.Fail(AssignServicemanError.ServicemanNotFound);

            candidates = candidates.Intersect(servicemanDepartements).ToList();
            if (candidates.Count == 0)
                return AssignServicemanResult.Fail(AssignServicemanError.ServicemanNotInDepartement);
        }

        var departementId = candidates[0];
        var assignments = servicemanIds
            .Select(servicemanId => new Resolve
            {
                TicketId = ticketId,
                UserId = servicemanId,
                DepartementId = departementId,
                Importance = request.Importance!.Value,
                State = ResolveState.NotFixed,
                EstimatedHours = request.EstimatedHours,
                Deadline = request.Deadline?.UtcDateTime
            })
            .ToList();

        if (!await tickets.AssignAsync(ticketId, departementId, assignments, now.UtcDateTime, ct))
            return AssignServicemanResult.Fail(AssignServicemanError.TicketAlreadyResolved);

        var updated = await tickets.GetByIdAsync(ticketId, ct);
        return AssignServicemanResult.Success(ToDto(updated!));
    }

    public async Task<DeleteTicketResult> DeleteAsync(Guid ticketId, CancellationToken ct = default) =>
        await tickets.DeleteAsync(ticketId, ct)
            ? DeleteTicketResult.Deleted
            : DeleteTicketResult.TicketNotFound;

    public async Task<UpdateResolveStateResult> UpdateResolveStateAsync(
        Guid callerId, Guid ticketId, UpdateResolveStateRequest request, CancellationToken ct = default)
    {
        var ticket = await tickets.GetByIdAsync(ticketId, ct);
        if (ticket is null)
            return UpdateResolveStateResult.Fail(UpdateResolveStateError.TicketNotFound);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();

        // A lead may update Resolves in departements they lead (one serviceman's, or all of them);
        // a serviceman may only update their own Resolve.
        var leadDepartements = await roles.GetDepartementIdsAsync(callerId, RoleType.DepartamentLead, ct);
        var targets = leadDepartements.Count > 0
            ? ticket.Resolves.Where(r => leadDepartements.Contains(r.DepartementId)
                                         && (request.ServicemanId is null || r.UserId == request.ServicemanId))
            : ticket.Resolves.Where(r => r.UserId == callerId
                                         && (request.ServicemanId is null || request.ServicemanId == callerId));

        var resolveIds = targets.Select(r => r.ResolveId).ToList();
        if (resolveIds.Count > 1 && (request.HoursSpent is not null || note is not null))
            return UpdateResolveStateResult.Fail(UpdateResolveStateError.DetailsNeedOneServiceman);

        if (resolveIds.Count > 0)
        {
            var change = new ResolveChange(request.State!.Value, request.HoursSpent, note);
            await tickets.UpdateResolvesAsync(ticketId, resolveIds, change, now, ct);
        }
        else if (!await TryStartUnassignedAsync(callerId, ticket, request, note, now, ct))
        {
            return UpdateResolveStateResult.Fail(UpdateResolveStateError.NothingToUpdate);
        }

        var updated = await tickets.GetByIdAsync(ticketId, ct);
        return UpdateResolveStateResult.Success(ToDto(updated!));
    }

    // A serviceman may start on a ticket of their departement before the lead assigns anyone.
    // It counts as NotUrgent until the lead assigns them with the real importance.
    private async Task<bool> TryStartUnassignedAsync(
        Guid callerId, Ticket ticket, UpdateResolveStateRequest request, string? note, DateTime now, CancellationToken ct)
    {
        if (request.State != ResolveState.InProgress
            || (request.ServicemanId is not null && request.ServicemanId != callerId)
            || ticket.Resolves.Count > 0
            || ticket.DepartementId is not { } departementId)
            return false;

        var servicemanDepartements = await roles.GetDepartementIdsAsync(callerId, RoleType.Serviceman, ct);
        if (!servicemanDepartements.Contains(departementId))
            return false;

        return await tickets.TryStartUnassignedAsync(new Resolve
        {
            TicketId = ticket.TicketId,
            UserId = callerId,
            DepartementId = departementId,
            Importance = Importance.NotUrgent,
            State = ResolveState.InProgress,
            HoursSpent = request.HoursSpent,
            Note = note
        }, now, ct);
    }

    private async Task<TicketScope> GetScopeAsync(Guid userId, CancellationToken ct)
    {
        var systemRole = await roles.GetSystemRoleAsync(userId, ct);
        var leadDepartements = await roles.GetDepartementIdsAsync(userId, RoleType.DepartamentLead, ct);
        return new TicketScope(userId, leadDepartements, SeesAll: systemRole is not null);
    }

    private static TicketDto ToDto(Ticket t) =>
        new(
            t.TicketId,
            t.TicketName,
            t.TicketBody,
            t.CreatedAt,
            t.ResolvedAt,
            t.Status,
            new TicketUserDto(t.User.UserId, t.User.Username),
            t.ReportedBy is null ? null : new TicketUserDto(t.ReportedBy.UserId, t.ReportedBy.Username),
            t.Departement is null ? null : new TicketDepartementDto(t.Departement.DepartementId, t.Departement.DepartementName),
            t.Category is null
                ? null
                : new TicketCategoryDto(t.Category.CategoryId, t.Category.CategoryName, t.Category.ParentCategory?.CategoryName),
            t.Location is null ? null : new TicketLocationDto(t.Location.LocationId, t.Location.LocationName),
            t.ParentTicketId,
            t.Resolves
                .Select(r => new ResolveDto(
                    r.ResolveId,
                    new TicketUserDto(r.Serviceman.User.UserId, r.Serviceman.User.Username),
                    r.Serviceman.Departement.DepartementId,
                    r.Serviceman.Departement.DepartementName,
                    r.Importance,
                    r.State,
                    r.EstimatedHours,
                    r.HoursSpent,
                    r.Deadline,
                    r.Note))
                .ToList());
}
