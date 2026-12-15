using API_RitehTS.Extensions;
using Infrastructure_RitehTS.Contracts.Auth;
using Infrastructure_RitehTS.Contracts.Interfaces;
using Infrastructure_RitehTS.Contracts.Tickets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API_RitehTS.Controllers;

[ApiController]
[Route("api/tickets")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class TicketsController(ITicketService ticketService) : ControllerBase
{
    [HttpGet("unresolved")]
    [ProducesResponseType<IReadOnlyList<TicketDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TicketDto>>> GetUnresolved(CancellationToken ct)
    {
        return Ok(await ticketService.GetUnresolvedAsync(ct));
    }

    [HttpPost]
    [ProducesResponseType<TicketDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TicketDto>> Create(CreateTicketRequest request, CancellationToken ct)
    {
        var ticket = await ticketService.CreateAsync(User.GetUserId(), request, ct);
        return StatusCode(StatusCodes.Status201Created, ticket);
    }

    [HttpPost("{ticketId:guid}/assign-serviceman")]
    [Authorize(Roles = AppRoles.DepartamentLead)]
    [ProducesResponseType<TicketDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDto>> AssignServiceman(
        Guid ticketId, AssignServicemanRequest request, CancellationToken ct)
    {
        var result = await ticketService.AssignServicemanAsync(User.GetUserId(), ticketId, request, ct);
        return result.Error switch
        {
            AssignServicemanError.None => StatusCode(StatusCodes.Status201Created, result.Ticket),
            AssignServicemanError.TicketNotFound =>
                Problem("Ticket not found.", statusCode: StatusCodes.Status404NotFound),
            AssignServicemanError.TicketAlreadyResolved =>
                Problem("Ticket is already resolved.", statusCode: StatusCodes.Status409Conflict),
            AssignServicemanError.ServicemanNotFound =>
                Problem("No serviceman with that id.", statusCode: StatusCodes.Status404NotFound),
            AssignServicemanError.ServicemanNotInYourDepartement =>
                Problem("You can only assign servicemen from a departement you lead.", statusCode: StatusCodes.Status403Forbidden),
            AssignServicemanError.AlreadyAssigned =>
                Problem("This serviceman is already assigned to the ticket.", statusCode: StatusCodes.Status409Conflict),
            _ => Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }

    [HttpDelete("{ticketId:guid}/delete")]
    [Authorize(Roles = AppRoles.DepartamentLead)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid ticketId, CancellationToken ct)
    {
        return await ticketService.DeleteAsync(User.GetUserId(), ticketId, ct) switch
        {
            DeleteTicketResult.Deleted => NoContent(),
            DeleteTicketResult.TicketNotFound =>
                Problem("Ticket not found.", statusCode: StatusCodes.Status404NotFound),
            DeleteTicketResult.NotYourDepartement =>
                Problem("You can only delete tickets that belong to your departement only.", statusCode: StatusCodes.Status403Forbidden),
            _ => Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }

    [HttpPatch("{ticketId:guid}/update-state")]
    [Authorize(Roles = $"{AppRoles.Serviceman},{AppRoles.DepartamentLead}")]
    [ProducesResponseType<TicketDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDto>> UpdateState(
        Guid ticketId, UpdateResolveStateRequest request, CancellationToken ct)
    {
        var result = await ticketService.UpdateResolveStateAsync(User.GetUserId(), ticketId, request, ct);
        return result.Error switch
        {
            UpdateResolveStateError.None => Ok(result.Ticket),
            UpdateResolveStateError.TicketNotFound =>
                Problem("Ticket not found.", statusCode: StatusCodes.Status404NotFound),
            UpdateResolveStateError.NothingToUpdate =>
                Problem("You can only update your own resolve, or resolves of servicemen in a departement you lead.",
                    statusCode: StatusCodes.Status403Forbidden),
            _ => Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }
}
