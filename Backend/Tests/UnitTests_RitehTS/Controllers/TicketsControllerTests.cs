using System.Reflection;
using API_RitehTS.Controllers;
using Infrastructure_RitehTS.Contracts.Interfaces;
using Infrastructure_RitehTS.Contracts.Tickets;
using Microsoft.AspNetCore.Authorization;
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
        Guid.NewGuid(), "Wi-Fi down", "No Wi-Fi in hall A", TestData.Now.UtcDateTime, null, TicketStatus.Open,
        new TicketUserDto(Guid.NewGuid(), "user1"), null, null, null, null, null, []);

    private readonly ITicketService _tickets = Substitute.For<ITicketService>();
    private readonly Guid _callerId = Guid.NewGuid();
    private readonly Guid _ticketId = Guid.NewGuid();

    private TicketsController CreateSut() =>
        TestData.SignedIn(new TicketsController(_tickets), TestData.Principal(_callerId));

    [TestMethod]
    public async Task GetTickets_PassesCallerIdFromTokenAndReturnsOkWithServiceResult()
    {
        var request = new GetTicketsRequest { Page = 2 };
        var tickets = new PagedResult<TicketDto>([Ticket], 2, 20, 21);
        _tickets.GetTicketsAsync(_callerId, request, Arg.Any<CancellationToken>()).Returns(tickets);

        var result = await CreateSut().GetTickets(request, CancellationToken.None);

        var ok = Assert.IsInstanceOfType<OkObjectResult>(result.Result);
        Assert.AreSame(tickets, ok.Value);
    }

    [TestMethod]
    public async Task Create_PassesCallerIdFromTokenAndReturns201()
    {
        var request = new CreateTicketRequest { TicketName = "Wi-Fi down", TicketBody = "No Wi-Fi in hall A" };
        _tickets.CreateAsync(_callerId, request, Arg.Any<CancellationToken>()).Returns(CreateTicketResult.Success(Ticket));

        var result = await CreateSut().Create(request, CancellationToken.None);

        var created = Assert.IsInstanceOfType<ObjectResult>(result.Result);
        Assert.AreEqual(StatusCodes.Status201Created, created.StatusCode);
        Assert.AreSame(Ticket, created.Value);
        await _tickets.Received(1).CreateAsync(_callerId, request, Arg.Any<CancellationToken>());
    }

    [TestMethod]
    [DataRow(CreateTicketError.CategoryNotFound, StatusCodes.Status404NotFound, "Category not found.", DisplayName = "Category not found")]
    [DataRow(CreateTicketError.CategoryIsGroup, StatusCodes.Status400BadRequest, "Choose one of this category's subcategories.", DisplayName = "Category group")]
    [DataRow(CreateTicketError.DepartementNotFound, StatusCodes.Status404NotFound, "Departement not found.", DisplayName = "Departement not found")]
    [DataRow(CreateTicketError.LocationNotFound, StatusCodes.Status404NotFound, "Location not found.", DisplayName = "Location not found")]
    [DataRow(CreateTicketError.ParentTicketNotFound, StatusCodes.Status404NotFound, "Parent ticket not found.", DisplayName = "Parent not found")]
    [DataRow(CreateTicketError.OnlyLeadsReportForOthers, StatusCodes.Status403Forbidden, "Only departement leads can open a ticket for someone else.", DisplayName = "Not a lead")]
    [DataRow(CreateTicketError.ReporterNotFound, StatusCodes.Status404NotFound, "The user who reported the problem was not found.", DisplayName = "Reporter not found")]
    public async Task Create_Failure_ReturnsMatchingProblem(CreateTicketError error, int expectedStatus, string expectedDetail)
    {
        _tickets.CreateAsync(Arg.Any<Guid>(), Arg.Any<CreateTicketRequest>(), Arg.Any<CancellationToken>())
            .Returns(CreateTicketResult.Fail(error));

        var result = await CreateSut().Create(new CreateTicketRequest(), CancellationToken.None);

        TestData.AssertProblem(result.Result, expectedStatus, expectedDetail);
    }

    [TestMethod]
    public async Task AssignServiceman_Success_PassesCallerAndRouteIdsAndReturns201()
    {
        var request = new AssignServicemanRequest { ServicemanIds = [Guid.NewGuid()], Importance = Importance.Urgent };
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
    [DataRow(AssignServicemanError.ServicemanNotFound, StatusCodes.Status404NotFound, "At least one of the given ids is not a serviceman.", DisplayName = "Serviceman not found")]
    [DataRow(AssignServicemanError.ServicemanNotInDepartement, StatusCodes.Status403Forbidden, "All servicemen must be from the departement that handles the ticket.", DisplayName = "Serviceman of another departement")]
    [DataRow(AssignServicemanError.NotYourDepartement, StatusCodes.Status403Forbidden, "You can only assign servicemen to tickets of a departement you lead.", DisplayName = "Ticket of another departement")]
    [DataRow(AssignServicemanError.DeadlineInPast, StatusCodes.Status400BadRequest, "The deadline must be in the future.", DisplayName = "Deadline in the past")]
    public async Task AssignServiceman_Failure_ReturnsMatchingProblem(AssignServicemanError error, int expectedStatus, string expectedDetail)
    {
        _tickets.AssignServicemanAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<AssignServicemanRequest>(), Arg.Any<CancellationToken>())
            .Returns(AssignServicemanResult.Fail(error));

        var result = await CreateSut().AssignServiceman(_ticketId, new AssignServicemanRequest(), CancellationToken.None);

        TestData.AssertProblem(result.Result, expectedStatus, expectedDetail);
    }

    [TestMethod]
    public async Task Delete_Deleted_PassesRouteIdAndReturns204()
    {
        _tickets.DeleteAsync(_ticketId, Arg.Any<CancellationToken>()).Returns(DeleteTicketResult.Deleted);

        var result = await CreateSut().Delete(_ticketId, CancellationToken.None);

        Assert.IsInstanceOfType<NoContentResult>(result);
        // Deleted is the enum's default value, so also prove the right id reached the service.
        await _tickets.Received(1).DeleteAsync(_ticketId, Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task Delete_UnknownTicket_ReturnsNotFoundProblem()
    {
        _tickets.DeleteAsync(_ticketId, Arg.Any<CancellationToken>()).Returns(DeleteTicketResult.TicketNotFound);

        var result = await CreateSut().Delete(_ticketId, CancellationToken.None);

        TestData.AssertProblem(result, StatusCodes.Status404NotFound, "Ticket not found.");
    }

    [TestMethod]
    [DataRow(nameof(TicketsController.Delete), "SuperAdmin", DisplayName = "Only a super admin deletes")]
    [DataRow(nameof(TicketsController.AssignServiceman), "DepartamentLead", DisplayName = "Only a lead assigns")]
    [DataRow(nameof(TicketsController.UpdateState), "Serviceman,DepartamentLead", DisplayName = "Servicemen and leads update")]
    [DataRow(nameof(TicketsController.GetTickets), null, DisplayName = "Everyone lists")]
    [DataRow(nameof(TicketsController.Create), null, DisplayName = "Everyone creates")]
    public void Endpoint_IsLimitedToTheseRoles(string action, string? expectedRoles)
    {
        var authorize = typeof(TicketsController).GetMethod(action)!.GetCustomAttribute<AuthorizeAttribute>();

        Assert.AreEqual(expectedRoles, authorize?.Roles);
        Assert.IsNotNull(typeof(TicketsController).GetCustomAttribute<AuthorizeAttribute>());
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
    [DataRow(UpdateResolveStateError.DetailsNeedOneServiceman, StatusCodes.Status400BadRequest, "Give a servicemanId when sending hoursSpent or a note for a ticket with several servicemen.", DisplayName = "Details for several servicemen")]
    public async Task UpdateState_Failure_ReturnsMatchingProblem(UpdateResolveStateError error, int expectedStatus, string expectedDetail)
    {
        _tickets.UpdateResolveStateAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<UpdateResolveStateRequest>(), Arg.Any<CancellationToken>())
            .Returns(UpdateResolveStateResult.Fail(error));

        var result = await CreateSut().UpdateState(_ticketId, new UpdateResolveStateRequest(), CancellationToken.None);

        TestData.AssertProblem(result.Result, expectedStatus, expectedDetail);
    }
}
