using Identity_RitehTS.Entities;
using Infrastructure_RitehTS.Repositories;
using Ticket_RitehTS.Entities;
using UnitTests_RitehTS.TestSupport;

namespace UnitTests_RitehTS.Repositories;

/// <summary>
/// Read queries only. The write operations (AddResolveAsync, DeleteAsync, UpdateResolveStatesAsync) rely on
/// PostgreSQL row locks, ExecuteUpdate/ExecuteDelete and transactions, which the in-memory provider cannot run.
/// </summary>
[TestClass]
public sealed class TicketRepositoryQueryTests
{
    private readonly InMemoryDb _db = new();
    private readonly User _creator = TestData.NewUser("user1");
    private readonly Role _itServiceman;
    private readonly Role _electricalServiceman;

    public TicketRepositoryQueryTests()
    {
        _itServiceman = TestData.AddRole(TestData.NewUser("it_serviceman1"), TestData.NewDepartement("IT Support"), RoleType.Serviceman);
        _electricalServiceman = TestData.AddRole(TestData.NewUser("electrical_serviceman"), TestData.NewDepartement("Electrical"), RoleType.Serviceman);
    }

    private Ticket Ticket(string name, int hoursAgo, DateTime? resolvedAt = null) =>
        TestData.NewTicket(_creator, name, TestData.Now.UtcDateTime.AddHours(-hoursAgo), resolvedAt);

    private void Store(params Ticket[] tickets) => _db.Seed(db =>
    {
        db.Departements.AddRange(_itServiceman.Departement, _electricalServiceman.Departement);
        db.Users.AddRange(_creator, _itServiceman.User, _electricalServiceman.User);
        db.Tickets.AddRange(tickets);
    });

    [TestMethod]
    public async Task GetUnresolvedAsync_OrdersByMostImportantResolveThenAge_UnassignedLast()
    {
        var unassignedOld = Ticket("unassigned old", 50);
        var notUrgent = Ticket("not urgent", 40);
        TestData.AddResolve(notUrgent, _itServiceman, Importance.NotUrgent);
        var mixed = Ticket("urgent and not urgent", 30); // ranked by its most important resolve
        TestData.AddResolve(mixed, _itServiceman, Importance.NotUrgent);
        TestData.AddResolve(mixed, _electricalServiceman, Importance.Urgent);
        var asapNewer = Ticket("asap newer", 5);
        TestData.AddResolve(asapNewer, _itServiceman, Importance.AsSoonAsPossible);
        var asapOlder = Ticket("asap older", 20);
        TestData.AddResolve(asapOlder, _electricalServiceman, Importance.AsSoonAsPossible);
        var resolved = Ticket("resolved asap", 60, resolvedAt: TestData.Now.UtcDateTime.AddHours(-1));
        TestData.AddResolve(resolved, _itServiceman, Importance.AsSoonAsPossible, ResolveState.Fixed);
        var unassignedNew = Ticket("unassigned new", 1);
        Store(unassignedOld, notUrgent, mixed, asapNewer, asapOlder, resolved, unassignedNew);
        await using var context = _db.NewContext();

        var result = await new TicketRepository(context).GetUnresolvedAsync();

        CollectionAssert.AreEqual(
            new[] { "asap older", "asap newer", "urgent and not urgent", "not urgent", "unassigned old", "unassigned new" },
            result.Select(t => t.TicketName).ToArray());
    }

    [TestMethod]
    public async Task GetByIdAsync_LoadsCreatorServicemenAndDepartements()
    {
        var ticket = Ticket("Wi-Fi down", 3);
        TestData.AddResolve(ticket, _itServiceman, Importance.Urgent, ResolveState.NeedAssistance);
        Store(ticket, Ticket("other", 2));
        await using var context = _db.NewContext();

        var loaded = await new TicketRepository(context).GetByIdAsync(ticket.TicketId);

        Assert.IsNotNull(loaded);
        Assert.AreEqual("user1", loaded.User.Username);
        var resolve = Assert.ContainsSingle(loaded.Resolves);
        Assert.AreEqual("it_serviceman1", resolve.Serviceman.User.Username);
        Assert.AreEqual("IT Support", resolve.Serviceman.Departement.DepartementName);
        Assert.AreEqual(ResolveState.NeedAssistance, resolve.State);
    }

    [TestMethod]
    public async Task GetByIdAsync_UnknownId_ReturnsNull()
    {
        Store(Ticket("only ticket", 1));
        await using var context = _db.NewContext();

        Assert.IsNull(await new TicketRepository(context).GetByIdAsync(Guid.NewGuid()));
    }
}
