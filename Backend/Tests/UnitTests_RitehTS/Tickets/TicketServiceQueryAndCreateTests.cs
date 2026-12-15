using Infrastructure_RitehTS.Contracts.Tickets;
using NSubstitute;
using Ticket_RitehTS.Entities;
using UnitTests_RitehTS.TestSupport;

namespace UnitTests_RitehTS.Tickets;

[TestClass]
public sealed class TicketServiceQueryAndCreateTests
{
    private readonly TicketServiceFixture _f = new();

    [TestMethod]
    public async Task GetUnresolvedAsync_MapsTicketsWithCreatorAndResolvesInRepositoryOrder()
    {
        var wifi = TestData.NewTicket(_f.Creator, "Wi-Fi down");
        var resolve = TestData.AddResolve(wifi, _f.ItServiceman1, Importance.AsSoonAsPossible, ResolveState.NeedAssistance);
        var chair = TestData.NewTicket(_f.Creator, "Broken chair");
        _f.Tickets.GetUnresolvedAsync(Arg.Any<CancellationToken>()).Returns(new List<Ticket> { wifi, chair });

        var result = await _f.CreateSut().GetUnresolvedAsync();

        Assert.HasCount(2, result);
        var first = result[0];
        Assert.AreEqual(wifi.TicketId, first.Id);
        Assert.AreEqual("Wi-Fi down", first.TicketName);
        Assert.AreEqual("Body of Wi-Fi down", first.TicketBody);
        Assert.AreEqual(wifi.CreatedAt, first.CreatedAt);
        Assert.IsNull(first.ResolvedAt);
        Assert.AreEqual(new TicketUserDto(_f.Creator.UserId, "user1"), first.CreatedBy);
        var resolveDto = Assert.ContainsSingle(first.Resolves);
        Assert.AreEqual(
            new ResolveDto(resolve.ResolveId, new TicketUserDto(_f.ItServiceman1.UserId, "it_serviceman1"),
                _f.It.DepartementId, "IT Support", Importance.AsSoonAsPossible, ResolveState.NeedAssistance),
            resolveDto);
        Assert.AreEqual("Broken chair", result[1].TicketName);
        Assert.IsEmpty(result[1].Resolves);
    }

    [TestMethod]
    public async Task GetUnresolvedAsync_NoTickets_ReturnsEmptyList()
    {
        _f.Tickets.GetUnresolvedAsync(Arg.Any<CancellationToken>()).Returns(new List<Ticket>());

        var result = await _f.CreateSut().GetUnresolvedAsync();

        Assert.IsEmpty(result);
    }

    [TestMethod]
    public async Task CreateAsync_TrimsTextStampsCreatorAndTime_ThenReturnsStoredTicket()
    {
        Ticket? added = null;
        _f.Tickets.Add(Arg.Do<Ticket>(t => added = t));
        _f.Tickets.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(_ => { added!.User = _f.Creator; return added; });
        var request = new CreateTicketRequest { TicketName = "  Projector broken  ", TicketBody = "\n No image in room 101. \t" };

        var result = await _f.CreateSut().CreateAsync(_f.Creator.UserId, request);

        Assert.IsNotNull(added);
        Assert.AreEqual(_f.Creator.UserId, added.UserId);
        Assert.AreEqual("Projector broken", added.TicketName);
        Assert.AreEqual("No image in room 101.", added.TicketBody);
        Assert.AreEqual(TestData.Now.UtcDateTime, added.CreatedAt);
        Assert.IsNull(added.ResolvedAt);
        Received.InOrder(() =>
        {
            _f.Tickets.Add(added);
            _f.Tickets.SaveChangesAsync(Arg.Any<CancellationToken>());
            _f.Tickets.GetByIdAsync(added.TicketId, Arg.Any<CancellationToken>());
        });
        Assert.AreEqual("Projector broken", result.TicketName);
        Assert.AreEqual(new TicketUserDto(_f.Creator.UserId, "user1"), result.CreatedBy);
        Assert.IsEmpty(result.Resolves);
    }
}
