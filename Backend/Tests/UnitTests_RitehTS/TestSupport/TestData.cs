using System.Security.Claims;
using Identity_RitehTS.Entities;
using Infrastructure_RitehTS.Contracts.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Ticket_RitehTS.Entities;

namespace UnitTests_RitehTS.TestSupport;

/// <summary>Builders for entity graphs, signed-in controllers and ProblemDetails assertions.</summary>
internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 15, 10, 30, 0, TimeSpan.Zero);

    // Real MVC services so ControllerBase.Problem(...) can build ProblemDetails.
    private static readonly IServiceProvider MvcServices =
        new ServiceCollection().AddLogging().AddMvcCore().Services.BuildServiceProvider();

    public static Departement NewDepartement(string name) => new()
    {
        DepartementId = Guid.NewGuid(),
        DepartementName = name,
        DepartementEmail = $"{name.Replace(' ', '-').ToLowerInvariant()}@ritehts.local"
    };

    public static User NewUser(string username, DateTime? deletedAt = null) => new()
    {
        UserId = Guid.NewGuid(),
        Username = username,
        Email = $"{username}@ritehts.local",
        PasswordHash = "not-a-real-hash",
        CreatedAt = Now.UtcDateTime.AddDays(-10),
        DeletedAt = deletedAt
    };

    public static Role AddRole(User user, Departement departement, RoleType roleType)
    {
        var role = new Role
        {
            RoleId = Guid.NewGuid(),
            UserId = user.UserId,
            DepartementId = departement.DepartementId,
            RoleType = roleType,
            User = user,
            Departement = departement
        };
        user.Roles.Add(role);
        departement.Roles.Add(role);
        return role;
    }

    public static Ticket NewTicket(User creator, string name = "Wi-Fi down", DateTime? createdAt = null, DateTime? resolvedAt = null,
        Departement? departement = null) => new()
    {
        TicketId = Guid.NewGuid(),
        UserId = creator.UserId,
        User = creator,
        TicketName = name,
        TicketBody = $"Body of {name}",
        CreatedAt = createdAt ?? Now.UtcDateTime.AddHours(-3),
        ResolvedAt = resolvedAt,
        Status = resolvedAt is null ? TicketStatus.Open : TicketStatus.Resolved,
        DepartementId = departement?.DepartementId,
        Departement = departement
    };

    public static Resolve AddResolve(
        Ticket ticket, Role serviceman, Importance importance = Importance.Urgent, ResolveState state = ResolveState.NotFixed)
    {
        var resolve = new Resolve
        {
            ResolveId = Guid.NewGuid(),
            TicketId = ticket.TicketId,
            Ticket = ticket,
            UserId = serviceman.UserId,
            DepartementId = serviceman.DepartementId,
            Serviceman = serviceman,
            Importance = importance,
            State = state
        };
        ticket.Resolves.Add(resolve);
        return resolve;
    }

    public static ClaimsPrincipal Principal(Guid userId, params Claim[] extraClaims)
    {
        var claims = new List<Claim> { new(JwtRegisteredClaimNames.Sub, userId.ToString()) };
        claims.AddRange(extraClaims);
        return new ClaimsPrincipal(new ClaimsIdentity(
            claims, "Test", JwtRegisteredClaimNames.UniqueName, AppClaims.Role));
    }

    public static TController SignedIn<TController>(TController controller, ClaimsPrincipal user)
        where TController : ControllerBase
    {
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user, RequestServices = MvcServices }
        };
        return controller;
    }

    public static ProblemDetails AssertProblem(IActionResult? result, int expectedStatus, string? expectedDetail)
    {
        var objectResult = Assert.IsInstanceOfType<ObjectResult>(result);
        Assert.AreEqual(expectedStatus, objectResult.StatusCode);
        var problem = Assert.IsInstanceOfType<ProblemDetails>(objectResult.Value);
        Assert.AreEqual(expectedStatus, problem.Status);
        if (expectedDetail is not null)
            Assert.AreEqual(expectedDetail, problem.Detail);
        return problem;
    }
}
