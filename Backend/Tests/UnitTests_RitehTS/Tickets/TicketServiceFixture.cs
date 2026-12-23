using Identity_RitehTS.Entities;
using Identity_RitehTS.Interfaces;
using Infrastructure_RitehTS.Services;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Ticket_RitehTS.Entities;
using Ticket_RitehTS.Interfaces;
using UnitTests_RitehTS.TestSupport;

namespace UnitTests_RitehTS.Tickets;

/// <summary>
/// A small "campus": IT Support (lead + two servicemen), Electrical (lead + one serviceman),
/// Facilities (lead only), with repository and role lookups faked.
/// </summary>
internal sealed class TicketServiceFixture
{
    public ITicketRepository Tickets { get; } = Substitute.For<ITicketRepository>();
    public IRoleRepository Roles { get; } = Substitute.For<IRoleRepository>();
    public IUserRepository Users { get; } = Substitute.For<IUserRepository>();
    public IDepartementRepository Departements { get; } = Substitute.For<IDepartementRepository>();
    public ICategoryRepository Categories { get; } = Substitute.For<ICategoryRepository>();
    public ILocationRepository Locations { get; } = Substitute.For<ILocationRepository>();
    public FakeTimeProvider Time { get; } = new(TestData.Now);

    public Departement It { get; } = TestData.NewDepartement("IT Support");
    public Departement Electrical { get; } = TestData.NewDepartement("Electrical");
    public Departement Facilities { get; } = TestData.NewDepartement("Facilities");

    public User Creator { get; } = TestData.NewUser("user1");
    public User ItLead { get; } = TestData.NewUser("it_lead");
    public User ElectricalLead { get; } = TestData.NewUser("electrical_lead");
    public User FacilitiesLead { get; } = TestData.NewUser("facilities_lead");

    public Role ItServiceman1 { get; }
    public Role ItServiceman2 { get; }
    public Role ElectricalServiceman { get; }

    public TicketServiceFixture()
    {
        // Anyone not configured below holds no role in any departement.
        Roles.GetDepartementIdsAsync(Arg.Any<Guid>(), Arg.Any<RoleType>(), Arg.Any<CancellationToken>())
            .Returns(new List<Guid>());
        Roles.GetSystemRoleAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((SystemRole?)null);
        Categories.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Category?)null);
        Tickets.AssignAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<IReadOnlyCollection<Resolve>>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(true);
        Tickets.TryStartUnassignedAsync(Arg.Any<Resolve>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(true);
        Tickets.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Ticket?)null);

        ItServiceman1 = TestData.AddRole(TestData.NewUser("it_serviceman1"), It, RoleType.Serviceman);
        ItServiceman2 = TestData.AddRole(TestData.NewUser("it_serviceman2"), It, RoleType.Serviceman);
        ElectricalServiceman = TestData.AddRole(TestData.NewUser("electrical_serviceman"), Electrical, RoleType.Serviceman);

        LeadOf(ItLead, It);
        LeadOf(ElectricalLead, Electrical);
        LeadOf(FacilitiesLead, Facilities);
        ServicemanIn(ItServiceman1.UserId, It);
        ServicemanIn(ItServiceman2.UserId, It);
        ServicemanIn(ElectricalServiceman.UserId, Electrical);
    }

    public TicketService CreateSut() => new(Tickets, Categories, Locations, Roles, Users, Departements, Time);

    public void LeadOf(User lead, params Departement[] departements) =>
        Roles.GetDepartementIdsAsync(lead.UserId, RoleType.DepartamentLead, Arg.Any<CancellationToken>())
            .Returns(departements.Select(d => d.DepartementId).ToList());

    public void ServicemanIn(Guid userId, params Departement[] departements) =>
        Roles.GetDepartementIdsAsync(userId, RoleType.Serviceman, Arg.Any<CancellationToken>())
            .Returns(departements.Select(d => d.DepartementId).ToList());

    /// <summary>Makes GetByIdAsync return <paramref name="ticket"/> for every lookup.</summary>
    public Ticket Stored(Ticket ticket)
    {
        Tickets.GetByIdAsync(ticket.TicketId, Arg.Any<CancellationToken>()).Returns(ticket);
        return ticket;
    }
}
