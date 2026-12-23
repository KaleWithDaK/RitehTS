using Infrastructure_RitehTS.Contracts.Tickets;
using NSubstitute;

namespace UnitTests_RitehTS.Tickets;

[TestClass]
public sealed class TicketServiceDeleteTests
{
    private readonly TicketServiceFixture _f = new();

    [TestMethod]
    [DataRow(true, DeleteTicketResult.Deleted, DisplayName = "Existing ticket")]
    [DataRow(false, DeleteTicketResult.TicketNotFound, DisplayName = "Unknown ticket")]
    public async Task DeleteAsync_ReportsWhetherTheTicketExisted(bool existed, DeleteTicketResult expected)
    {
        var ticketId = Guid.NewGuid();
        _f.Tickets.DeleteAsync(ticketId, Arg.Any<CancellationToken>()).Returns(existed);

        Assert.AreEqual(expected, await _f.CreateSut().DeleteAsync(ticketId));
    }
}
