using Identity_RitehTS.Entities;
using Infrastructure_RitehTS.Repositories;
using Ticket_RitehTS.Entities;
using Ticket_RitehTS.Interfaces;
using UnitTests_RitehTS.TestSupport;

namespace UnitTests_RitehTS.Repositories;

/// <summary>
/// Read queries only. The write operations (AssignAsync, TryStartUnassignedAsync, DeleteAsync, UpdateResolvesAsync) rely on
/// PostgreSQL row locks, ExecuteUpdate/ExecuteDelete and transactions, which the in-memory provider cannot run.
/// </summary>
[TestClass]
public sealed class TicketRepositoryQueryTests
{
    private static readonly TicketScope Everything = new(Guid.NewGuid(), [], SeesAll: true);
    private static readonly TicketFilter NoFilter = new([], null, 1, 100);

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
    public async Task GetPageAsync_OrdersByMostImportantResolveThenAge_UnassignedThenResolvedLast()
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

        var result = await new TicketRepository(context).GetPageAsync(Everything, NoFilter);

        CollectionAssert.AreEqual(
            new[] { "asap older", "asap newer", "urgent and not urgent", "not urgent", "unassigned old", "unassigned new", "resolved asap" },
            result.Items.Select(t => t.TicketName).ToArray());
    }

    private async Task<string[]> NamesFor(TicketScope scope, TicketFilter? filter = null)
    {
        await using var context = _db.NewContext();
        var page = await new TicketRepository(context).GetPageAsync(scope, filter ?? NoFilter);
        return page.Items.Select(t => t.TicketName).Order().ToArray();
    }

    [TestMethod]
    public async Task GetPageAsync_ShowsOnlyTicketsWithinTheCallersScope()
    {
        var it = _itServiceman.Departement;
        var electrical = _electricalServiceman.Departement;
        var other = TestData.NewUser("user2");
        var reported = TestData.NewTicket(other, "reported by user1", departement: electrical);
        reported.ReportedByUserId = _creator.UserId;
        var itAssigned = TestData.NewTicket(other, "it assigned", departement: it);
        TestData.AddResolve(itAssigned, _itServiceman);
        var itOpen = TestData.NewTicket(other, "it open", departement: it);
        var shared = TestData.NewTicket(other, "electrical with it help", departement: electrical);
        TestData.AddResolve(shared, _itServiceman);
        var old = TestData.NewTicket(other, "no departement");
        var own = TestData.NewTicket(_creator, "own", departement: electrical);
        Store(reported, itAssigned, itOpen, shared, old, own);

        CollectionAssert.AreEqual(new[] { "own", "reported by user1" }, await NamesFor(new(_creator.UserId, [], false)));
        CollectionAssert.AreEqual(new[] { "electrical with it help", "it assigned" }, await NamesFor(new(_itServiceman.UserId, [], false)));
        CollectionAssert.AreEqual(
            new[] { "electrical with it help", "it assigned", "it open", "no departement" },
            await NamesFor(new(Guid.NewGuid(), [it.DepartementId], false)));
        Assert.IsEmpty(await NamesFor(new(Guid.NewGuid(), [], false)));
        Assert.HasCount(6, await NamesFor(Everything));

        await using var context = _db.NewContext();
        var repository = new TicketRepository(context);
        Assert.IsTrue(await repository.IsVisibleAsync(own.TicketId, new(_creator.UserId, [], false)));
        Assert.IsFalse(await repository.IsVisibleAsync(itOpen.TicketId, new(_creator.UserId, [], false)));
        Assert.IsFalse(await repository.IsVisibleAsync(Guid.NewGuid(), Everything));
    }

    [TestMethod]
    public async Task GetPageAsync_FiltersByStatusAndCategoryIncludingSubcategories()
    {
        Category NewCategory(string name, Category? parent = null) =>
            new() { CategoryId = Guid.NewGuid(), CategoryName = name, ParentCategory = parent, ParentCategoryId = parent?.CategoryId };
        var office = NewCategory("Office");
        var hardware = NewCategory("Hardware", office);
        var printer = NewCategory("Printer", hardware);
        var lab = NewCategory("Lab");
        Ticket In(string name, Category? category, TicketStatus status)
        {
            var ticket = Ticket(name, 1);
            ticket.Category = category;
            ticket.CategoryId = category?.CategoryId;
            ticket.Status = status;
            return ticket;
        }
        Store(In("office", office, TicketStatus.Open), In("hardware", hardware, TicketStatus.Received),
            In("printer", printer, TicketStatus.InProgress), In("lab", lab, TicketStatus.Open), In("none", null, TicketStatus.Open));

        CollectionAssert.AreEqual(new[] { "hardware", "office", "printer" }, await NamesFor(Everything, NoFilter with { CategoryId = office.CategoryId }));
        CollectionAssert.AreEqual(new[] { "printer" }, await NamesFor(Everything, NoFilter with { CategoryId = printer.CategoryId }));
        CollectionAssert.AreEqual(
            new[] { "hardware", "printer" },
            await NamesFor(Everything, NoFilter with { Statuses = [TicketStatus.Received, TicketStatus.InProgress] }));
    }

    [TestMethod]
    public async Task GetPageAsync_ReturnsRequestedPageAndTotalCount()
    {
        Store(Ticket("first", 5), Ticket("second", 4), Ticket("third", 3));
        await using var context = _db.NewContext();

        var page = await new TicketRepository(context).GetPageAsync(Everything, NoFilter with { Page = 2, PageSize = 2 });

        Assert.AreEqual("third", Assert.ContainsSingle(page.Items).TicketName);
        Assert.AreEqual(3, page.TotalCount);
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
