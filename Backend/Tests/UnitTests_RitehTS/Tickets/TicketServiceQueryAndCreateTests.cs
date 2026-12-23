using Identity_RitehTS.Entities;
using Infrastructure_RitehTS.Contracts.Tickets;
using NSubstitute;
using Ticket_RitehTS.Entities;
using Ticket_RitehTS.Interfaces;
using UnitTests_RitehTS.TestSupport;

namespace UnitTests_RitehTS.Tickets;

[TestClass]
public sealed class TicketServiceQueryAndCreateTests
{
    private readonly TicketServiceFixture _f = new();
    private readonly Category _projector;
    private Ticket? _added;

    public TicketServiceQueryAndCreateTests()
    {
        var lectureHall = new Category { CategoryId = Guid.NewGuid(), CategoryName = "Lecture hall" };
        _projector = new Category
        {
            CategoryId = Guid.NewGuid(), CategoryName = "Projector", ParentCategory = lectureHall,
            ParentCategoryId = lectureHall.CategoryId, DepartementId = _f.It.DepartementId
        };
        _f.Categories.GetByIdAsync(lectureHall.CategoryId, Arg.Any<CancellationToken>()).Returns(lectureHall);
        _f.Categories.GetByIdAsync(_projector.CategoryId, Arg.Any<CancellationToken>()).Returns(_projector);
        _f.Tickets.Add(Arg.Do<Ticket>(t => { t.User = _f.Creator; _added = t; }));
        _f.Tickets.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(_ => _added);
    }

    private CreateTicketRequest Request() =>
        new() { TicketName = "Projector broken", TicketBody = "No image", CategoryId = _projector.CategoryId };

    private async Task AssertRejected(CreateTicketError expected, User caller, CreateTicketRequest request)
    {
        var result = await _f.CreateSut().CreateAsync(caller.UserId, request);

        Assert.AreEqual(expected, result.Error);
        Assert.IsNull(result.Ticket);
        Assert.IsNull(_added);
    }

    [TestMethod]
    public async Task GetTicketsAsync_MapsEveryFieldAndPageInfo()
    {
        var wifi = TestData.NewTicket(_f.Creator, "Wi-Fi down", departement: _f.It);
        wifi.Status = TicketStatus.InProgress;
        wifi.Category = _projector;
        wifi.Location = new Location { LocationId = Guid.NewGuid(), LocationName = "P5" };
        wifi.ReportedBy = _f.FacilitiesLead;
        wifi.ParentTicketId = Guid.NewGuid();
        var resolve = TestData.AddResolve(wifi, _f.ItServiceman1, Importance.AsSoonAsPossible, ResolveState.InProgress);
        resolve.EstimatedHours = 2;
        resolve.HoursSpent = 1.5m;
        resolve.Deadline = TestData.Now.UtcDateTime.AddDays(1);
        resolve.Note = "New router needed";
        var chair = TestData.NewTicket(_f.Creator, "Broken chair");
        _f.Tickets.GetPageAsync(Arg.Any<TicketScope>(), Arg.Any<TicketFilter>(), Arg.Any<CancellationToken>())
            .Returns(new TicketPage([wifi, chair], 12));

        var result = await _f.CreateSut().GetTicketsAsync(_f.Creator.UserId, new GetTicketsRequest { Page = 2, PageSize = 10 });

        Assert.AreEqual((2, 10, 12), (result.Page, result.PageSize, result.TotalCount));
        Assert.HasCount(2, result.Items);
        var first = result.Items[0];
        Assert.AreEqual(wifi.TicketId, first.Id);
        Assert.AreEqual("Wi-Fi down", first.TicketName);
        Assert.AreEqual("Body of Wi-Fi down", first.TicketBody);
        Assert.AreEqual(wifi.CreatedAt, first.CreatedAt);
        Assert.IsNull(first.ResolvedAt);
        Assert.AreEqual(TicketStatus.InProgress, first.Status);
        Assert.AreEqual(new TicketUserDto(_f.Creator.UserId, "user1"), first.CreatedBy);
        Assert.AreEqual(new TicketUserDto(_f.FacilitiesLead.UserId, "facilities_lead"), first.ReportedBy);
        Assert.AreEqual(new TicketDepartementDto(_f.It.DepartementId, "IT Support"), first.Departement);
        Assert.AreEqual(new TicketCategoryDto(_projector.CategoryId, "Projector", "Lecture hall"), first.Category);
        Assert.AreEqual(new TicketLocationDto(wifi.Location.LocationId, "P5"), first.Location);
        Assert.AreEqual(wifi.ParentTicketId, first.ParentTicketId);
        Assert.AreEqual(
            new ResolveDto(resolve.ResolveId, new TicketUserDto(_f.ItServiceman1.UserId, "it_serviceman1"),
                _f.It.DepartementId, "IT Support", Importance.AsSoonAsPossible, ResolveState.InProgress,
                2, 1.5m, TestData.Now.UtcDateTime.AddDays(1), "New router needed"),
            Assert.ContainsSingle(first.Resolves));

        var second = result.Items[1];
        Assert.AreEqual("Broken chair", second.TicketName);
        Assert.IsNull(second.ReportedBy);
        Assert.IsNull(second.Departement);
        Assert.IsNull(second.Category);
        Assert.IsNull(second.Location);
        Assert.IsEmpty(second.Resolves);
    }

    [TestMethod]
    [DataRow(null, false, DisplayName = "No system role")]
    [DataRow(SystemRole.SuperAdmin, true, DisplayName = "Super admin")]
    [DataRow(SystemRole.InstitutionHead, true, DisplayName = "Institution head")]
    public async Task GetTicketsAsync_BuildsScopeFromTheCallersRolesAndPassesFilter(SystemRole? systemRole, bool seesAll)
    {
        var categoryId = Guid.NewGuid();
        _f.Roles.GetSystemRoleAsync(_f.ItLead.UserId, Arg.Any<CancellationToken>()).Returns(systemRole);
        TicketScope? scope = null;
        TicketFilter? filter = null;
        _f.Tickets.GetPageAsync(Arg.Do<TicketScope>(s => scope = s), Arg.Do<TicketFilter>(f => filter = f), Arg.Any<CancellationToken>())
            .Returns(new TicketPage([], 0));

        await _f.CreateSut().GetTicketsAsync(_f.ItLead.UserId,
            new GetTicketsRequest { Status = [TicketStatus.Open], CategoryId = categoryId, Page = 3, PageSize = 5 });

        Assert.IsNotNull(scope);
        Assert.AreEqual(_f.ItLead.UserId, scope.UserId);
        Assert.AreEqual(_f.It.DepartementId, Assert.ContainsSingle(scope.LeadDepartementIds));
        Assert.AreEqual(seesAll, scope.SeesAll);
        Assert.IsNotNull(filter);
        Assert.AreEqual(TicketStatus.Open, Assert.ContainsSingle(filter.Statuses));
        Assert.AreEqual((categoryId, 3, 5), (filter.CategoryId, filter.Page, filter.PageSize));
    }

    [TestMethod]
    public async Task CreateAsync_WithCategory_RoutesToItsDepartementAndReturnsStoredTicket()
    {
        var request = Request() with { TicketName = "  Projector broken  ", TicketBody = "\n No image in room 101. \t" };

        var result = await _f.CreateSut().CreateAsync(_f.Creator.UserId, request);

        Assert.AreEqual(CreateTicketError.None, result.Error);
        Assert.IsNotNull(_added);
        Assert.AreEqual(_f.Creator.UserId, _added.UserId);
        Assert.AreEqual("Projector broken", _added.TicketName);
        Assert.AreEqual("No image in room 101.", _added.TicketBody);
        Assert.AreEqual(TestData.Now.UtcDateTime, _added.CreatedAt);
        Assert.IsNull(_added.ResolvedAt);
        Assert.AreEqual(TicketStatus.Open, _added.Status);
        Assert.AreEqual(_projector.CategoryId, _added.CategoryId);
        Assert.AreEqual(_f.It.DepartementId, _added.DepartementId);
        Assert.IsNull(_added.LocationId);
        Assert.IsNull(_added.ParentTicketId);
        Assert.IsNull(_added.ReportedByUserId);
        Received.InOrder(() =>
        {
            _f.Tickets.Add(_added);
            _f.Tickets.SaveChangesAsync(Arg.Any<CancellationToken>());
            _f.Tickets.GetByIdAsync(_added.TicketId, Arg.Any<CancellationToken>());
        });
        Assert.IsNotNull(result.Ticket);
        Assert.AreEqual("Projector broken", result.Ticket.TicketName);
    }

    [TestMethod]
    public async Task CreateAsync_WithDepartementLocationAndParent_StoresThem()
    {
        var (locationId, parentId) = (Guid.NewGuid(), Guid.NewGuid());
        _f.Departements.ExistsAsync(_f.Facilities.DepartementId, Arg.Any<CancellationToken>()).Returns(true);
        _f.Locations.ExistsAsync(locationId, Arg.Any<CancellationToken>()).Returns(true);
        _f.Tickets.IsVisibleAsync(parentId, Arg.Is<TicketScope>(s => s.UserId == _f.ItServiceman1.UserId), Arg.Any<CancellationToken>()).Returns(true);

        var result = await _f.CreateSut().CreateAsync(_f.ItServiceman1.UserId, Request() with
        {
            CategoryId = null, DepartementId = _f.Facilities.DepartementId, LocationId = locationId, ParentTicketId = parentId
        });

        Assert.AreEqual(CreateTicketError.None, result.Error);
        Assert.IsNotNull(_added);
        Assert.IsNull(_added.CategoryId);
        Assert.AreEqual(_f.Facilities.DepartementId, _added.DepartementId);
        Assert.AreEqual(locationId, _added.LocationId);
        Assert.AreEqual(parentId, _added.ParentTicketId);
    }

    [TestMethod]
    public async Task CreateAsync_LeadReportingForSomeone_KeepsLeadAsCreator()
    {
        _f.Users.IsActiveAsync(_f.Creator.UserId, Arg.Any<CancellationToken>()).Returns(true);

        var result = await _f.CreateSut().CreateAsync(_f.ItLead.UserId, Request() with { ReportedByUserId = _f.Creator.UserId });

        Assert.AreEqual(CreateTicketError.None, result.Error);
        Assert.IsNotNull(_added);
        Assert.AreEqual(_f.ItLead.UserId, _added.UserId);
        Assert.AreEqual(_f.Creator.UserId, _added.ReportedByUserId);
    }

    [TestMethod]
    public Task CreateAsync_UnknownCategory_IsRejected() =>
        AssertRejected(CreateTicketError.CategoryNotFound, _f.Creator, Request() with { CategoryId = Guid.NewGuid() });

    [TestMethod]
    public Task CreateAsync_CategoryGroup_IsRejected() =>
        AssertRejected(CreateTicketError.CategoryIsGroup, _f.Creator, Request() with { CategoryId = _projector.ParentCategoryId });

    [TestMethod]
    public Task CreateAsync_UnknownDepartement_IsRejected() =>
        AssertRejected(CreateTicketError.DepartementNotFound, _f.Creator, Request() with { CategoryId = null, DepartementId = Guid.NewGuid() });

    [TestMethod]
    public Task CreateAsync_UnknownLocation_IsRejected() =>
        AssertRejected(CreateTicketError.LocationNotFound, _f.Creator, Request() with { LocationId = Guid.NewGuid() });

    [TestMethod]
    public Task CreateAsync_ParentTheCallerCannotSee_IsRejected() =>
        AssertRejected(CreateTicketError.ParentTicketNotFound, _f.Creator, Request() with { ParentTicketId = Guid.NewGuid() });

    [TestMethod]
    public Task CreateAsync_ServicemanReportingForSomeone_IsRejected() =>
        AssertRejected(CreateTicketError.OnlyLeadsReportForOthers, _f.ItServiceman1.User, Request() with { ReportedByUserId = _f.Creator.UserId });

    [TestMethod]
    public Task CreateAsync_LeadReportingForUnknownUser_IsRejected() =>
        AssertRejected(CreateTicketError.ReporterNotFound, _f.ItLead, Request() with { ReportedByUserId = Guid.NewGuid() });
}
