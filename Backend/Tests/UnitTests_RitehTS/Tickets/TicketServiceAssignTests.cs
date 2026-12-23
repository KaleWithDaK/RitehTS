using Identity_RitehTS.Entities;
using Infrastructure_RitehTS.Contracts.Tickets;
using NSubstitute;
using Ticket_RitehTS.Entities;
using UnitTests_RitehTS.TestSupport;

namespace UnitTests_RitehTS.Tickets;

[TestClass]
public sealed class TicketServiceAssignTests
{
    private readonly TicketServiceFixture _f = new();

    private static AssignServicemanRequest Request(params Guid[] servicemanIds) =>
        new() { ServicemanIds = servicemanIds, Importance = Importance.Urgent };

    private Task<AssignServicemanResult> Assign(User lead, Ticket ticket, AssignServicemanRequest request) =>
        _f.CreateSut().AssignServicemanAsync(lead.UserId, ticket.TicketId, request);

    private async Task AssertFailed(AssignServicemanError expected, AssignServicemanResult result)
    {
        Assert.AreEqual(expected, result.Error);
        Assert.IsNull(result.Ticket);
        await _f.Tickets.DidNotReceive().AssignAsync(
            Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<IReadOnlyCollection<Resolve>>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    // Records what reaches the repository.
    private List<(Guid DepartementId, Resolve[] Resolves)> CaptureAssignments()
    {
        var calls = new List<(Guid, Resolve[])>();
        _f.Tickets.AssignAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<IReadOnlyCollection<Resolve>>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                calls.Add((call.ArgAt<Guid>(1), call.ArgAt<IReadOnlyCollection<Resolve>>(2).ToArray()));
                return true;
            });
        return calls;
    }

    [TestMethod]
    public async Task AssignServicemanAsync_UnknownTicket_ReturnsTicketNotFound()
    {
        var result = await Assign(_f.ItLead, TestData.NewTicket(_f.Creator), Request(_f.ItServiceman1.UserId));

        await AssertFailed(AssignServicemanError.TicketNotFound, result);
    }

    [TestMethod]
    public async Task AssignServicemanAsync_ResolvedTicket_ReturnsAlreadyResolved()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator, resolvedAt: TestData.Now.UtcDateTime.AddHours(-1), departement: _f.It));

        await AssertFailed(AssignServicemanError.TicketAlreadyResolved, await Assign(_f.ItLead, ticket, Request(_f.ItServiceman1.UserId)));
    }

    [TestMethod]
    public async Task AssignServicemanAsync_ResolvedByTheTimeItIsSaved_ReturnsAlreadyResolved()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator, departement: _f.It));
        _f.Tickets.AssignAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<IReadOnlyCollection<Resolve>>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(false);

        var result = await Assign(_f.ItLead, ticket, Request(_f.ItServiceman1.UserId));

        Assert.AreEqual(AssignServicemanError.TicketAlreadyResolved, result.Error);
    }

    [TestMethod]
    [DataRow(0, AssignServicemanError.DeadlineInPast, DisplayName = "Deadline right now is too late")]
    [DataRow(1, AssignServicemanError.None, DisplayName = "Deadline a second from now")]
    public async Task AssignServicemanAsync_Deadline_MustBeInTheFuture(int secondsFromNow, AssignServicemanError expected)
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator, departement: _f.It));

        var result = await Assign(_f.ItLead, ticket, Request(_f.ItServiceman1.UserId) with { Deadline = TestData.Now.AddSeconds(secondsFromNow) });

        Assert.AreEqual(expected, result.Error);
    }

    [TestMethod]
    public async Task AssignServicemanAsync_TargetIsNotAServiceman_ReturnsServicemanNotFound()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator, departement: _f.It));

        await AssertFailed(AssignServicemanError.ServicemanNotFound,
            await Assign(_f.ItLead, ticket, Request(_f.ItServiceman1.UserId, _f.Creator.UserId)));
    }

    [TestMethod]
    public async Task AssignServicemanAsync_TicketOfAnotherDepartement_ReturnsNotYourDepartement()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator, departement: _f.Electrical));

        await AssertFailed(AssignServicemanError.NotYourDepartement,
            await Assign(_f.ItLead, ticket, Request(_f.ItServiceman1.UserId)));
    }

    [TestMethod]
    public async Task AssignServicemanAsync_OneServicemanFromAnotherDepartement_AssignsNobody()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator, departement: _f.It));

        await AssertFailed(AssignServicemanError.ServicemanNotInDepartement,
            await Assign(_f.ItLead, ticket, Request(_f.ItServiceman1.UserId, _f.ElectricalServiceman.UserId)));
    }

    [TestMethod]
    public async Task AssignServicemanAsync_SeveralServicemen_AssignsEachOnceWithTheSamePlan()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator, departement: _f.It));
        var calls = CaptureAssignments();
        var request = Request(_f.ItServiceman1.UserId, _f.ItServiceman2.UserId, _f.ItServiceman1.UserId) with
        {
            EstimatedHours = 2.5m,
            Deadline = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.FromHours(1))
        };

        var result = await Assign(_f.ItLead, ticket, request);

        Assert.AreEqual(AssignServicemanError.None, result.Error);
        var (departementId, resolves) = Assert.ContainsSingle(calls);
        Assert.AreEqual(_f.It.DepartementId, departementId);
        CollectionAssert.AreEqual(new[] { _f.ItServiceman1.UserId, _f.ItServiceman2.UserId }, resolves.Select(r => r.UserId).ToArray());
        foreach (var resolve in resolves)
        {
            Assert.AreEqual(ticket.TicketId, resolve.TicketId);
            Assert.AreEqual(_f.It.DepartementId, resolve.DepartementId);
            Assert.AreEqual(Importance.Urgent, resolve.Importance);
            Assert.AreEqual(ResolveState.NotFixed, resolve.State);
            Assert.AreEqual(2.5m, resolve.EstimatedHours);
            Assert.AreEqual(new DateTime(2026, 12, 20, 11, 0, 0, DateTimeKind.Utc), resolve.Deadline);
            Assert.AreEqual(DateTimeKind.Utc, resolve.Deadline!.Value.Kind);
        }
    }

    [TestMethod]
    public async Task AssignServicemanAsync_ServicemanAlreadyOnTicket_IsAccepted()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator, departement: _f.It));
        TestData.AddResolve(ticket, _f.ItServiceman1);
        var calls = CaptureAssignments();

        var result = await Assign(_f.ItLead, ticket, Request(_f.ItServiceman1.UserId));

        Assert.AreEqual(AssignServicemanError.None, result.Error);
        Assert.AreEqual(_f.ItServiceman1.UserId, Assert.ContainsSingle(Assert.ContainsSingle(calls).Resolves).UserId);
    }

    [TestMethod]
    public async Task AssignServicemanAsync_TicketWithoutDepartement_UsesTheOneLeadAndServicemenShare()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator));
        var multi = TestData.NewUser("multi_serviceman");
        _f.ServicemanIn(multi.UserId, _f.Electrical, _f.Facilities);
        _f.LeadOf(_f.FacilitiesLead, _f.It, _f.Facilities);
        var calls = CaptureAssignments();

        var result = await Assign(_f.FacilitiesLead, ticket, Request(multi.UserId));

        Assert.AreEqual(AssignServicemanError.None, result.Error);
        Assert.AreEqual(_f.Facilities.DepartementId, Assert.ContainsSingle(calls).DepartementId);
    }

    [TestMethod]
    public async Task AssignServicemanAsync_Success_ReturnsReloadedTicket()
    {
        var ticket = TestData.NewTicket(_f.Creator, departement: _f.It);
        var reloaded = TestData.NewTicket(_f.Creator, departement: _f.It);
        reloaded.TicketId = ticket.TicketId;
        TestData.AddResolve(reloaded, _f.ItServiceman1);
        _f.Tickets.GetByIdAsync(ticket.TicketId, Arg.Any<CancellationToken>()).Returns(ticket, reloaded);

        var result = await Assign(_f.ItLead, ticket, Request(_f.ItServiceman1.UserId));

        Assert.IsNotNull(result.Ticket);
        Assert.AreEqual("it_serviceman1", Assert.ContainsSingle(result.Ticket.Resolves).Serviceman.Username);
    }
}
