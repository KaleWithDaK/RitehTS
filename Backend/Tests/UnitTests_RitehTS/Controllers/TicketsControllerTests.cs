using API_RitehTS.Controllers;
using Infrastructure_RitehTS.Contracts.Interfaces;
using Infrastructure_RitehTS.Contracts.Tickets;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using Ticket_RitehTS.Entities;
using UnitTests_RitehTS.TestSupport;

namespace UnitTests_RitehTS.Controllers;

[TestClass]
public sealed class TicketsControllerTests
{
    private static readonly TicketDto Ticket = new(
        Guid.NewGuid(), "Wi-Fi down", "No Wi-Fi in hall A", TestData.Now.UtcDateTime, null,
        new TicketUserDto(Guid.NewGuid(), "user1"), []);

    private readonly ITicketService _tickets = Substitute.For<ITicketService>();
    private readonly Guid _callerId = Guid.NewGuid();
    private readonly Guid _ticketId = Guid.NewGuid();

    private TicketsController CreateSut() =>
        TestData.SignedIn(new TicketsController(_tickets), TestData.Principal(_callerId));

    [TestMethod]
    public async Task GetUnresolved_ReturnsOkWithServiceResult()
    {
        IReadOnlyList<TicketDto> tickets = [Ticket];
        _tickets.GetUnresolvedAsync(Arg.Any<CancellationToken>()).Returns(tickets);

        var result = await CreateSut().GetUnresolved(CancellationToken.None);

        var ok = Assert.IsInstanceOfType<OkObjectResult>(result.Result);
        Assert.AreSame(tickets, ok.Value);
    }

    [TestMethod]
    public async Task Create_PassesCallerIdFromTokenAndReturns201()
    {
        var request = new CreateTicketRequest { TicketName = "Wi-Fi down", TicketBody = "No Wi-Fi in hall A" };
        _tickets.CreateAsync(_callerId, request, Arg.Any<CancellationToken>()).Returns(Ticket);

        var result = await CreateSut().Create(request, CancellationToken.None);

        var created = Assert.IsInstanceOfType<ObjectResult>(result.Result);
        Assert.AreEqual(StatusCodes.Status201Created, created.StatusCode);
        Assert.AreSame(Ticket, created.Value);
        await _tickets.Received(1).CreateAsync(_callerId, request, Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task AssignServiceman_Success_PassesCallerAndRouteIdsAndReturns201()
    {
        var request = new AssignServicemanRequest { ServicemanId = Guid.NewGuid(), Importance = Importance.Urgent };
        _tickets.AssignServicemanAsync(_callerId, _ticketId, request, Arg.Any<CancellationToken>())
            .Returns(AssignServicemanResult.Success(Ticket));

        var result = await CreateSut().AssignServiceman(_ticketId, request, CancellationToken.None);

        var created = Assert.IsInstanceOfType<ObjectResult>(result.Result);
        Assert.AreEqual(StatusCodes.Status201Created, created.StatusCode);
        Assert.AreSame(Ticket, created.Value);
    }

    [TestMethod]
    [DataRow(AssignServicemanError.TicketNotFound, StatusCodes.Status404NotFound, "Ticket not found.", DisplayName = "Ticket not found")]
    [DataRow(AssignServicemanError.TicketAlreadyResolved, StatusCodes.Status409Conflict, "Ticket is already resolved.", DisplayName = "Ticket resolved")]
    [DataRow(AssignServicemanError.ServicemanNotFound, StatusCodes.Status404NotFound, "No serviceman with that id.", DisplayName = "Serviceman not found")]
    [DataRow(AssignServicemanError.ServicemanNotInYourDepartement, StatusCodes.Status403Forbidden, "You can only assign servicemen from a departement you lead.", DisplayName = "Other departement")]
    [DataRow(AssignServicemanError.AlreadyAssigned, StatusCodes.Status409Conflict, "This serviceman is already assigned to the ticket.", DisplayName = "Already assigned")]
    public async Task AssignServiceman_Failure_ReturnsMatchingProblem(AssignServicemanError error, int expectedStatus, string expectedDetail)
    {
        _tickets.AssignServicemanAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<AssignServicemanRequest>(), Arg.Any<CancellationToken>())
            .Returns(AssignServicemanResult.Fail(error));

        var result = await CreateSut().AssignServiceman(_ticketId, new AssignServicemanRequest(), CancellationToken.None);

        TestData.AssertProblem(result.Result, expectedStatus, expectedDetail);
    }

    [TestMethod]
    public async Task Delete_Deleted_PassesCallerAndRouteIdsAndReturns204()
    {
        _tickets.DeleteAsync(_callerId, _ticketId, Arg.Any<CancellationToken>()).Returns(DeleteTicketResult.Deleted);

        var result = await CreateSut().Delete(_ticketId, CancellationToken.None);

        Assert.IsInstanceOfType<NoContentResult>(result);
        // Deleted is the enum's default value, so also prove the right ids reached the service.
        await _tickets.Received(1).DeleteAsync(_callerId, _ticketId, Arg.Any<CancellationToken>());
    }

    [TestMethod]
    [DataRow(DeleteTicketResult.TicketNotFound, StatusCodes.Status404NotFound, "Ticket not found.", DisplayName = "Ticket not found")]
    [DataRow(DeleteTicketResult.NotYourDepartement, StatusCodes.Status403Forbidden, "You can only delete tickets that belong to your departement only.", DisplayName = "Not your departement")]
    public async Task Delete_Failure_ReturnsMatchingProblem(DeleteTicketResult outcome, int expectedStatus, string expectedDetail)
    {
        _tickets.DeleteAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(outcome);

        var result = await CreateSut().Delete(_ticketId, CancellationToken.None);

        TestData.AssertProblem(result, expectedStatus, expectedDetail);
    }

    [TestMethod]
    public async Task UpdateState_Success_PassesCallerAndRouteIdsAndReturns200()
    {
        var request = new UpdateResolveStateRequest { State = ResolveState.Fixed };
        _tickets.UpdateResolveStateAsync(_callerId, _ticketId, request, Arg.Any<CancellationToken>())
            .Returns(UpdateResolveStateResult.Success(Ticket));

        var result = await CreateSut().UpdateState(_ticketId, request, CancellationToken.None);

        var ok = Assert.IsInstanceOfType<OkObjectResult>(result.Result);
        Assert.AreSame(Ticket, ok.Value);
    }

    [TestMethod]
    [DataRow(UpdateResolveStateError.TicketNotFound, StatusCodes.Status404NotFound, "Ticket not found.", DisplayName = "Ticket not found")]
    [DataRow(UpdateResolveStateError.NothingToUpdate, StatusCodes.Status403Forbidden, "You can only update your own resolve, or resolves of servicemen in a departement you lead.", DisplayName = "Nothing to update")]
    public async Task UpdateState_Failure_ReturnsMatchingProblem(UpdateResolveStateError error, int expectedStatus, string expectedDetail)
    {
        _tickets.UpdateResolveStateAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<UpdateResolveStateRequest>(), Arg.Any<CancellationToken>())
            .Returns(UpdateResolveStateResult.Fail(error));

        var result = await CreateSut().UpdateState(_ticketId, new UpdateResolveStateRequest(), CancellationToken.None);

        TestData.AssertProblem(result.Result, expectedStatus, expectedDetail);
    }
}
