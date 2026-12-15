using Infrastructure_RitehTS.Contracts.Tickets;
using NSubstitute;
using UnitTests_RitehTS.TestSupport;

namespace UnitTests_RitehTS.Tickets;

[TestClass]
public sealed class TicketServiceDeleteTests
{
    private readonly TicketServiceFixture _f = new();

    private async Task AssertNotDeleted() =>
        await _f.Tickets.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());

    [TestMethod]
    public async Task DeleteAsync_UnknownTicket_ReturnsTicketNotFound()
    {
        var result = await _f.CreateSut().DeleteAsync(_f.ItLead.UserId, Guid.NewGuid());

        Assert.AreEqual(DeleteTicketResult.TicketNotFound, result);
        await AssertNotDeleted();
    }

    [TestMethod]
    public async Task DeleteAsync_UnassignedTicket_ReturnsNotYourDepartement()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator));

        var result = await _f.CreateSut().DeleteAsync(_f.ItLead.UserId, ticket.TicketId);

        Assert.AreEqual(DeleteTicketResult.NotYourDepartement, result);
        await AssertNotDeleted();
    }

    [TestMethod]
    public async Task DeleteAsync_TicketOfAnotherDepartement_ReturnsNotYourDepartement()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator));
        TestData.AddResolve(ticket, _f.ItServiceman1);

        var result = await _f.CreateSut().DeleteAsync(_f.FacilitiesLead.UserId, ticket.TicketId);

        Assert.AreEqual(DeleteTicketResult.NotYourDepartement, result);
        await AssertNotDeleted();
    }

    [TestMethod]
    public async Task DeleteAsync_TicketSharedWithAnotherDepartement_ReturnsNotYourDepartement()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator));
        TestData.AddResolve(ticket, _f.ItServiceman1);
        TestData.AddResolve(ticket, _f.ElectricalServiceman);

        var result = await _f.CreateSut().DeleteAsync(_f.ItLead.UserId, ticket.TicketId);

        Assert.AreEqual(DeleteTicketResult.NotYourDepartement, result);
        await AssertNotDeleted();
    }

    [TestMethod]
    public async Task DeleteAsync_TicketOnlyInLeadsDepartement_DeletesIt()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator));
        TestData.AddResolve(ticket, _f.ItServiceman1);
        TestData.AddResolve(ticket, _f.ItServiceman2);
        _f.Tickets.DeleteAsync(ticket.TicketId, Arg.Any<CancellationToken>()).Returns(true);

        var result = await _f.CreateSut().DeleteAsync(_f.ItLead.UserId, ticket.TicketId);

        Assert.AreEqual(DeleteTicketResult.Deleted, result);
        await _f.Tickets.Received(1).DeleteAsync(ticket.TicketId, Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task DeleteAsync_LeadOfEveryInvolvedDepartement_DeletesSharedTicket()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator));
        TestData.AddResolve(ticket, _f.ItServiceman1);
        TestData.AddResolve(ticket, _f.ElectricalServiceman);
        _f.LeadOf(_f.ItLead, _f.It, _f.Electrical);
        _f.Tickets.DeleteAsync(ticket.TicketId, Arg.Any<CancellationToken>()).Returns(true);

        var result = await _f.CreateSut().DeleteAsync(_f.ItLead.UserId, ticket.TicketId);

        Assert.AreEqual(DeleteTicketResult.Deleted, result);
    }

    [TestMethod]
    public async Task DeleteAsync_TicketDisappearsBeforeDelete_ReturnsTicketNotFound()
    {
        var ticket = _f.Stored(TestData.NewTicket(_f.Creator));
        TestData.AddResolve(ticket, _f.ItServiceman1);
        _f.Tickets.DeleteAsync(ticket.TicketId, Arg.Any<CancellationToken>()).Returns(false);

        var result = await _f.CreateSut().DeleteAsync(_f.ItLead.UserId, ticket.TicketId);

        Assert.AreEqual(DeleteTicketResult.TicketNotFound, result);
    }
}
