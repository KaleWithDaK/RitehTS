using Identity_RitehTS.Entities;
using Ticket_RitehTS.Entities;
using UnitTests_RitehTS.TestSupport;

namespace UnitTests_RitehTS.Tickets;

[TestClass]
public sealed class TicketStatusTests
{
    private static readonly DateTime Now = TestData.Now.UtcDateTime;

    private static Ticket TicketWith(TicketStatus status, params ResolveState[] states)
    {
        var ticket = TestData.NewTicket(TestData.NewUser("user1"), resolvedAt: status == TicketStatus.Resolved ? Now.AddHours(-1) : null);
        ticket.Status = status;
        var departement = TestData.NewDepartement("IT Support");
        foreach (var state in states)
            TestData.AddResolve(ticket, TestData.AddRole(TestData.NewUser("serviceman"), departement, RoleType.Serviceman), state: state);
        return ticket;
    }

    [TestMethod]
    [DataRow(TicketStatus.Open, new ResolveState[0], TicketStatus.Open, DisplayName = "Nobody assigned stays open")]
    [DataRow(TicketStatus.Open, new[] { ResolveState.NotFixed }, TicketStatus.Received, DisplayName = "Assigned but not started is received")]
    [DataRow(TicketStatus.Received, new[] { ResolveState.InProgress, ResolveState.NotFixed }, TicketStatus.InProgress, DisplayName = "One serviceman started")]
    [DataRow(TicketStatus.Received, new[] { ResolveState.NeedAssistance }, TicketStatus.InProgress, DisplayName = "Needing assistance counts as started")]
    [DataRow(TicketStatus.Received, new[] { ResolveState.Fixed, ResolveState.NotFixed }, TicketStatus.InProgress, DisplayName = "Only part of the team is done")]
    [DataRow(TicketStatus.InProgress, new[] { ResolveState.NotFixed }, TicketStatus.InProgress, DisplayName = "Started work does not go back to received")]
    [DataRow(TicketStatus.Resolved, new[] { ResolveState.NotFixed }, TicketStatus.InProgress, DisplayName = "Resolved ticket is reopened")]
    public void RefreshStatus_NotEverythingFixed_IsUnresolved(TicketStatus before, ResolveState[] states, TicketStatus expected)
    {
        var ticket = TicketWith(before, states);

        ticket.RefreshStatus(Now);

        Assert.AreEqual(expected, ticket.Status);
        Assert.IsNull(ticket.ResolvedAt);
    }

    [TestMethod]
    public void RefreshStatus_EverythingFixed_IsResolvedNow()
    {
        var ticket = TicketWith(TicketStatus.InProgress, ResolveState.Fixed, ResolveState.Fixed);

        ticket.RefreshStatus(Now);

        Assert.AreEqual(TicketStatus.Resolved, ticket.Status);
        Assert.AreEqual(Now, ticket.ResolvedAt);
    }

    [TestMethod]
    public void RefreshStatus_AlreadyResolved_KeepsTheOriginalTime()
    {
        var ticket = TicketWith(TicketStatus.Resolved, ResolveState.Fixed);

        ticket.RefreshStatus(Now);

        Assert.AreEqual(Now.AddHours(-1), ticket.ResolvedAt);
    }

    [TestMethod]
    [DataRow(ResolveState.InProgress, ResolveState.InProgress, DisplayName = "Work in progress carries on")]
    [DataRow(ResolveState.NeedAssistance, ResolveState.NotFixed, DisplayName = "Stuck work starts over")]
    [DataRow(ResolveState.Fixed, ResolveState.NotFixed, DisplayName = "Finished work has to be redone")]
    public void Reassign_ReplacesPlanAndKeepsReportedWork(ResolveState before, ResolveState expected)
    {
        var resolve = new Resolve { Importance = Importance.NotUrgent, State = before, EstimatedHours = 1, HoursSpent = 3, Note = "Waiting for a part" };

        resolve.Reassign(Importance.AsSoonAsPossible, 5, Now.AddDays(1));

        Assert.AreEqual(expected, resolve.State);
        Assert.AreEqual(Importance.AsSoonAsPossible, resolve.Importance);
        Assert.AreEqual(5, resolve.EstimatedHours);
        Assert.AreEqual(Now.AddDays(1), resolve.Deadline);
        Assert.AreEqual(3, resolve.HoursSpent);
        Assert.AreEqual("Waiting for a part", resolve.Note);
    }
}
