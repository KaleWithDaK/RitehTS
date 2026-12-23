using Infrastructure_RitehTS.Contracts.Tickets;
using NSubstitute;
using Ticket_RitehTS.Entities;
using Ticket_RitehTS.Interfaces;
using UnitTests_RitehTS.TestSupport;

namespace UnitTests_RitehTS.Tickets;

[TestClass]
public sealed class TicketServiceUpdateStateTests
{
    private readonly TicketServiceFixture _f = new();
    private readonly Ticket _ticket;
    private readonly Resolve _it1;
    private readonly Resolve _it2;
    private readonly Resolve _electrical;

    public TicketServiceUpdateStateTests()
    {
        // One ticket worked on by two IT servicemen and one electrical serviceman.
        _ticket = _f.Stored(TestData.NewTicket(_f.Creator));
        _it1 = TestData.AddResolve(_ticket, _f.ItServiceman1, state: ResolveState.NeedAssistance);
        _it2 = TestData.AddResolve(_ticket, _f.ItServiceman2, state: ResolveState.NeedAssistance);
        _electrical = TestData.AddResolve(_ticket, _f.ElectricalServiceman);
    }

    private static UpdateResolveStateRequest Request(ResolveState state, Guid? servicemanId = null) =>
        new() { State = state, ServicemanId = servicemanId };

    private Task<UpdateResolveStateResult> Update(Guid callerId, UpdateResolveStateRequest request) =>
        _f.CreateSut().UpdateResolveStateAsync(callerId, _ticket.TicketId, request);

    private Task AssertUpdated(ResolveState state, params Resolve[] expected) =>
        AssertUpdated(new ResolveChange(state), expected);

    private async Task AssertUpdated(ResolveChange change, params Resolve[] expected)
    {
        var expectedIds = expected.Select(r => r.ResolveId).OrderBy(id => id).ToArray();
        await _f.Tickets.Received(1).UpdateResolvesAsync(
            _ticket.TicketId,
            Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.OrderBy(id => id).SequenceEqual(expectedIds)),
            change,
            TestData.Now.UtcDateTime,
            Arg.Any<CancellationToken>());
    }

    private async Task AssertNothingUpdated(UpdateResolveStateResult result)
    {
        Assert.AreEqual(UpdateResolveStateError.NothingToUpdate, result.Error);
        Assert.IsNull(result.Ticket);
        await _f.Tickets.DidNotReceive().UpdateResolvesAsync(
            Arg.Any<Guid>(), Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<ResolveChange>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task UpdateResolveStateAsync_UnknownTicket_ReturnsTicketNotFound()
    {
        var result = await _f.CreateSut().UpdateResolveStateAsync(_f.ItLead.UserId, Guid.NewGuid(), Request(ResolveState.Fixed));

        Assert.AreEqual(UpdateResolveStateError.TicketNotFound, result.Error);
        await _f.Tickets.DidNotReceive().UpdateResolvesAsync(
            Arg.Any<Guid>(), Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<ResolveChange>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task UpdateResolveStateAsync_LeadWithoutServicemanId_UpdatesEveryResolveOfTheirDepartementOnly()
    {
        var result = await Update(_f.ItLead.UserId, Request(ResolveState.Fixed));

        Assert.AreEqual(UpdateResolveStateError.None, result.Error);
        await AssertUpdated(ResolveState.Fixed, _it1, _it2);
    }

    [TestMethod]
    public async Task UpdateResolveStateAsync_LeadWithServicemanId_UpdatesOnlyThatServicemansResolve()
    {
        var result = await Update(_f.ItLead.UserId, Request(ResolveState.NotFixed, _f.ItServiceman2.UserId));

        Assert.AreEqual(UpdateResolveStateError.None, result.Error);
        await AssertUpdated(ResolveState.NotFixed, _it2);
    }

    [TestMethod]
    public async Task UpdateResolveStateAsync_LeadNamingServicemanOfAnotherDepartement_ReturnsNothingToUpdate()
    {
        var result = await Update(_f.ItLead.UserId, Request(ResolveState.Fixed, _f.ElectricalServiceman.UserId));

        await AssertNothingUpdated(result);
    }

    [TestMethod]
    public async Task UpdateResolveStateAsync_LeadOfUninvolvedDepartement_ReturnsNothingToUpdate()
    {
        var result = await Update(_f.FacilitiesLead.UserId, Request(ResolveState.Fixed));

        await AssertNothingUpdated(result);
    }

    [TestMethod]
    public async Task UpdateResolveStateAsync_ServicemanWithoutServicemanId_UpdatesOwnResolveOnly()
    {
        var result = await Update(_f.ItServiceman1.UserId, Request(ResolveState.Fixed));

        Assert.AreEqual(UpdateResolveStateError.None, result.Error);
        await AssertUpdated(ResolveState.Fixed, _it1);
    }

    [TestMethod]
    public async Task UpdateResolveStateAsync_ServicemanNamingThemself_UpdatesOwnResolve()
    {
        var result = await Update(_f.ElectricalServiceman.UserId, Request(ResolveState.NeedAssistance, _f.ElectricalServiceman.UserId));

        Assert.AreEqual(UpdateResolveStateError.None, result.Error);
        await AssertUpdated(ResolveState.NeedAssistance, _electrical);
    }

    [TestMethod]
    public async Task UpdateResolveStateAsync_ServicemanNamingAnotherServiceman_ReturnsNothingToUpdate()
    {
        var result = await Update(_f.ItServiceman1.UserId, Request(ResolveState.Fixed, _f.ItServiceman2.UserId));

        await AssertNothingUpdated(result);
    }

    [TestMethod]
    public async Task UpdateResolveStateAsync_ServicemanNotAssignedToTicket_ReturnsNothingToUpdate()
    {
        var outsider = TestData.NewUser("facilities_serviceman");

        var result = await Update(outsider.UserId, Request(ResolveState.Fixed));

        await AssertNothingUpdated(result);
    }

    [TestMethod]
    public async Task UpdateResolveStateAsync_Success_ReturnsReloadedTicketIncludingResolvedAt()
    {
        var resolvedAt = TestData.Now.UtcDateTime;
        var reloaded = TestData.NewTicket(_f.Creator, resolvedAt: resolvedAt);
        reloaded.TicketId = _ticket.TicketId;
        TestData.AddResolve(reloaded, _f.ItServiceman1, state: ResolveState.Fixed);
        _f.Tickets.GetByIdAsync(_ticket.TicketId, Arg.Any<CancellationToken>()).Returns(_ticket, reloaded);

        var result = await Update(_f.ItServiceman1.UserId, Request(ResolveState.Fixed));

        Assert.IsNotNull(result.Ticket);
        Assert.AreEqual(resolvedAt, result.Ticket.ResolvedAt);
        Assert.AreEqual(ResolveState.Fixed, Assert.ContainsSingle(result.Ticket.Resolves).State);
    }

    [TestMethod]
    public async Task UpdateResolveStateAsync_HoursAndNoteForOneServiceman_ArePassedOnTrimmed()
    {
        var result = await Update(_f.ItServiceman1.UserId,
            Request(ResolveState.Fixed) with { HoursSpent = 1.5m, Note = "  Replaced the power supply. " });

        Assert.AreEqual(UpdateResolveStateError.None, result.Error);
        await AssertUpdated(new ResolveChange(ResolveState.Fixed, 1.5m, "Replaced the power supply."), _it1);
    }

    [TestMethod]
    public async Task UpdateResolveStateAsync_BlankNote_KeepsTheStoredNote()
    {
        await Update(_f.ItServiceman1.UserId, Request(ResolveState.Fixed) with { Note = "  " });

        await AssertUpdated(ResolveState.Fixed, _it1);
    }

    [TestMethod]
    [DataRow(2, null, DisplayName = "Hours")]
    [DataRow(null, "Done", DisplayName = "Note")]
    public async Task UpdateResolveStateAsync_HoursOrNoteForSeveralServicemen_AreRejected(int? hours, string? note)
    {
        var result = await Update(_f.ItLead.UserId, Request(ResolveState.Fixed) with { HoursSpent = hours, Note = note });

        Assert.AreEqual(UpdateResolveStateError.DetailsNeedOneServiceman, result.Error);
        await _f.Tickets.DidNotReceive().UpdateResolvesAsync(
            Arg.Any<Guid>(), Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<ResolveChange>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task UpdateResolveStateAsync_StartingUnassignedTicketOfOwnDepartement_AssignsCaller()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator, departement: _f.It));
        Resolve? started = null;
        _f.Tickets.TryStartUnassignedAsync(Arg.Do<Resolve>(r => started = r), TestData.Now.UtcDateTime, Arg.Any<CancellationToken>()).Returns(true);

        var result = await _f.CreateSut().UpdateResolveStateAsync(
            _f.ItServiceman1.UserId, ticket.TicketId, Request(ResolveState.InProgress) with { Note = "Probably the motherboard" });

        Assert.AreEqual(UpdateResolveStateError.None, result.Error);
        Assert.IsNotNull(started);
        Assert.AreEqual(ticket.TicketId, started.TicketId);
        Assert.AreEqual(_f.ItServiceman1.UserId, started.UserId);
        Assert.AreEqual(_f.It.DepartementId, started.DepartementId);
        Assert.AreEqual(ResolveState.InProgress, started.State);
        Assert.AreEqual(Importance.NotUrgent, started.Importance);
        Assert.AreEqual("Probably the motherboard", started.Note);
    }

    [TestMethod]
    public async Task UpdateResolveStateAsync_SomeoneElseStartedFirst_ReturnsNothingToUpdate()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator, departement: _f.It));
        _f.Tickets.TryStartUnassignedAsync(Arg.Any<Resolve>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(false);

        var result = await _f.CreateSut().UpdateResolveStateAsync(_f.ItServiceman1.UserId, ticket.TicketId, Request(ResolveState.InProgress));

        Assert.AreEqual(UpdateResolveStateError.NothingToUpdate, result.Error);
    }

    [TestMethod]
    [DataRow("other departement", DisplayName = "Ticket of another departement")]
    [DataRow("no departement", DisplayName = "Ticket without a departement")]
    [DataRow("assigned", DisplayName = "Ticket somebody else is on")]
    [DataRow("fixed", DisplayName = "Skipping straight to fixed")]
    [DataRow("for colleague", DisplayName = "Starting it for a colleague")]
    public async Task UpdateResolveStateAsync_NotAllowedToStart_ReturnsNothingToUpdate(string scenario)
    {
        var departement = scenario switch { "other departement" => _f.Electrical, "no departement" => null, _ => _f.It };
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator, departement: departement));
        if (scenario == "assigned")
            TestData.AddResolve(ticket, _f.ItServiceman2);
        var request = Request(
            scenario == "fixed" ? ResolveState.Fixed : ResolveState.InProgress,
            scenario == "for colleague" ? _f.ItServiceman2.UserId : null);

        var result = await _f.CreateSut().UpdateResolveStateAsync(_f.ItServiceman1.UserId, ticket.TicketId, request);

        Assert.AreEqual(UpdateResolveStateError.NothingToUpdate, result.Error);
        await _f.Tickets.DidNotReceive().TryStartUnassignedAsync(Arg.Any<Resolve>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }
}
