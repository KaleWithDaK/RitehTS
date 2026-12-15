using API_RitehTS.Extensions;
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
}
