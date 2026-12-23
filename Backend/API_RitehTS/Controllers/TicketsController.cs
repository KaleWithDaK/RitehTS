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
    [HttpGet]
    [ProducesResponseType<PagedResult<TicketDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<TicketDto>>> GetTickets(
        [FromQuery] GetTicketsRequest request, CancellationToken ct)
    {
        return Ok(await ticketService.GetTicketsAsync(User.GetUserId(), request, ct));
    }

    [HttpPost("create-ticket")]
    [ProducesResponseType<TicketDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDto>> Create(CreateTicketRequest request, CancellationToken ct)
    {
        var result = await ticketService.CreateAsync(User.GetUserId(), request, ct);
        return result.Error switch
        {
            CreateTicketError.None => StatusCode(StatusCodes.Status201Created, result.Ticket),
            CreateTicketError.CategoryNotFound =>
                Problem("Category not found.", statusCode: StatusCodes.Status404NotFound),
            CreateTicketError.CategoryIsGroup =>
                Problem("Choose one of this category's subcategories.", statusCode: StatusCodes.Status400BadRequest),
            CreateTicketError.DepartementNotFound =>
                Problem("Departement not found.", statusCode: StatusCodes.Status404NotFound),
            CreateTicketError.LocationNotFound =>
                Problem("Location not found.", statusCode: StatusCodes.Status404NotFound),
            CreateTicketError.ParentTicketNotFound =>
                Problem("Parent ticket not found.", statusCode: StatusCodes.Status404NotFound),
            CreateTicketError.OnlyLeadsReportForOthers =>
                Problem("Only departement leads can open a ticket for someone else.", statusCode: StatusCodes.Status403Forbidden),
            CreateTicketError.ReporterNotFound =>
                Problem("The user who reported the problem was not found.", statusCode: StatusCodes.Status404NotFound),
            _ => Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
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
            AssignServicemanError.DeadlineInPast =>
                Problem("The deadline must be in the future.", statusCode: StatusCodes.Status400BadRequest),
            AssignServicemanError.NotYourDepartement =>
                Problem("You can only assign servicemen to tickets of a departement you lead.", statusCode: StatusCodes.Status403Forbidden),
            AssignServicemanError.ServicemanNotFound =>
                Problem("At least one of the given ids is not a serviceman.", statusCode: StatusCodes.Status404NotFound),
            AssignServicemanError.ServicemanNotInDepartement =>
                Problem("All servicemen must be from the departement that handles the ticket.", statusCode: StatusCodes.Status403Forbidden),
            _ => Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }

    [HttpDelete("{ticketId:guid}/delete-ticket")]
    [Authorize(Roles = AppRoles.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid ticketId, CancellationToken ct)
    {
        return await ticketService.DeleteAsync(ticketId, ct) switch
        {
            DeleteTicketResult.Deleted => NoContent(),
            DeleteTicketResult.TicketNotFound =>
                Problem("Ticket not found.", statusCode: StatusCodes.Status404NotFound),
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
            UpdateResolveStateError.DetailsNeedOneServiceman =>
                Problem("Give a servicemanId when sending hoursSpent or a note for a ticket with several servicemen.",
                    statusCode: StatusCodes.Status400BadRequest),
            _ => Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }
}
