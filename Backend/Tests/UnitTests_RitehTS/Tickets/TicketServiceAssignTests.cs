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

    private AssignServicemanRequest Request(Guid servicemanId, Importance importance = Importance.Urgent) =>
        new() { ServicemanId = servicemanId, Importance = importance };

    private async Task AssertNothingAdded() =>
        await _f.Tickets.DidNotReceive().AddResolveAsync(Arg.Any<Resolve>(), Arg.Any<CancellationToken>());

    [TestMethod]
    public async Task AssignServicemanAsync_UnknownTicket_ReturnsTicketNotFound()
    {
        var result = await _f.CreateSut().AssignServicemanAsync(_f.ItLead.UserId, Guid.NewGuid(), Request(_f.ItServiceman1.UserId));

        Assert.AreEqual(AssignServicemanError.TicketNotFound, result.Error);
        Assert.IsNull(result.Ticket);
        await AssertNothingAdded();
    }

    [TestMethod]
    public async Task AssignServicemanAsync_ResolvedTicket_ReturnsAlreadyResolvedBeforeCheckingRoles()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator, resolvedAt: TestData.Now.UtcDateTime.AddHours(-1)));

        var result = await _f.CreateSut().AssignServicemanAsync(_f.ItLead.UserId, ticket.TicketId, Request(_f.ItServiceman1.UserId));

        Assert.AreEqual(AssignServicemanError.TicketAlreadyResolved, result.Error);
        await _f.Roles.DidNotReceive().GetDepartementIdsAsync(Arg.Any<Guid>(), Arg.Any<RoleType>(), Arg.Any<CancellationToken>());
        await AssertNothingAdded();
    }

    [TestMethod]
    public async Task AssignServicemanAsync_TargetIsNotAServiceman_ReturnsServicemanNotFound()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator));
        var regularUser = TestData.NewUser("user2");
        _f.ServicemanIn(regularUser.UserId); // no Serviceman role anywhere

        var result = await _f.CreateSut().AssignServicemanAsync(_f.ItLead.UserId, ticket.TicketId, Request(regularUser.UserId));

        Assert.AreEqual(AssignServicemanError.ServicemanNotFound, result.Error);
        await AssertNothingAdded();
    }

    [TestMethod]
    public async Task AssignServicemanAsync_ServicemanFromAnotherDepartement_ReturnsNotInYourDepartement()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator));

        var result = await _f.CreateSut().AssignServicemanAsync(
            _f.ItLead.UserId, ticket.TicketId, Request(_f.ElectricalServiceman.UserId));

        Assert.AreEqual(AssignServicemanError.ServicemanNotInYourDepartement, result.Error);
        await AssertNothingAdded();
    }

    [TestMethod]
    public async Task AssignServicemanAsync_ServicemanAlreadyOnTicket_ReturnsAlreadyAssigned()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator));
        TestData.AddResolve(ticket, _f.ItServiceman1);

        var result = await _f.CreateSut().AssignServicemanAsync(_f.ItLead.UserId, ticket.TicketId, Request(_f.ItServiceman1.UserId));

        Assert.AreEqual(AssignServicemanError.AlreadyAssigned, result.Error);
        await AssertNothingAdded();
    }

    [TestMethod]
    public async Task AssignServicemanAsync_ValidAssignment_AddsNotFixedResolveAndReturnsReloadedTicket()
    {
        var ticket = TestData.NewTicket(_f.Creator);
        var reloaded = TestData.NewTicket(_f.Creator);
        reloaded.TicketId = ticket.TicketId;
        TestData.AddResolve(reloaded, _f.ItServiceman1, Importance.AsSoonAsPossible);
        _f.Tickets.GetByIdAsync(ticket.TicketId, Arg.Any<CancellationToken>()).Returns(ticket, reloaded);
        Resolve? added = null;
        await _f.Tickets.AddResolveAsync(Arg.Do<Resolve>(r => added = r), Arg.Any<CancellationToken>());

        var result = await _f.CreateSut().AssignServicemanAsync(
            _f.ItLead.UserId, ticket.TicketId, Request(_f.ItServiceman1.UserId, Importance.AsSoonAsPossible));

        Assert.AreEqual(AssignServicemanError.None, result.Error);
        Assert.IsNotNull(added);
        Assert.AreEqual(ticket.TicketId, added.TicketId);
        Assert.AreEqual(_f.ItServiceman1.UserId, added.UserId);
        Assert.AreEqual(_f.It.DepartementId, added.DepartementId);
        Assert.AreEqual(Importance.AsSoonAsPossible, added.Importance);
        Assert.AreEqual(ResolveState.NotFixed, added.State);
        Assert.IsNotNull(result.Ticket);
        Assert.AreEqual("it_serviceman1", Assert.ContainsSingle(result.Ticket.Resolves).Serviceman.Username);
    }

    [TestMethod]
    public async Task AssignServicemanAsync_ServicemanInSeveralDepartements_UsesTheOneTheLeadLeads()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator));
        var multi = TestData.NewUser("multi_serviceman");
        _f.ServicemanIn(multi.UserId, _f.Electrical, _f.Facilities);
        _f.LeadOf(_f.FacilitiesLead, _f.It, _f.Facilities);
        Resolve? added = null;
        await _f.Tickets.AddResolveAsync(Arg.Do<Resolve>(r => added = r), Arg.Any<CancellationToken>());

        var result = await _f.CreateSut().AssignServicemanAsync(_f.FacilitiesLead.UserId, ticket.TicketId, Request(multi.UserId));

        Assert.AreEqual(AssignServicemanError.None, result.Error);
        Assert.IsNotNull(added);
        Assert.AreEqual(_f.Facilities.DepartementId, added.DepartementId);
    }
}
