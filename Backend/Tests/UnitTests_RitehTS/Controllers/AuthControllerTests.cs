using System.Security.Claims;
using API_RitehTS.Controllers;
using Infrastructure_RitehTS.Contracts.Auth;
using Infrastructure_RitehTS.Contracts.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using NSubstitute;
using UnitTests_RitehTS.TestSupport;

namespace UnitTests_RitehTS.Controllers;

[TestClass]
public sealed class AuthControllerTests
{
    private static readonly AuthResponse Response = new(
        "signed-token", TestData.Now.UtcDateTime.AddHours(1),
        new UserDto(Guid.NewGuid(), "user1@ritehts.local", "user1", [AppRoles.User], []));

    private readonly IAuthService _auth = Substitute.For<IAuthService>();

    private AuthController CreateSut() => TestData.SignedIn(new AuthController(_auth), new ClaimsPrincipal());

    [TestMethod]
    public async Task Signup_Success_Returns201WithAuthResponse()
    {
        var request = new SignupRequest { Email = "user1@ritehts.local", Username = "user1", Password = "Password123!" };
        _auth.SignupAsync(request, Arg.Any<CancellationToken>()).Returns(AuthResult.Success(Response));

        var result = await CreateSut().Signup(request, CancellationToken.None);

        var created = Assert.IsInstanceOfType<ObjectResult>(result);
        Assert.AreEqual(StatusCodes.Status201Created, created.StatusCode);
        Assert.AreSame(Response, created.Value);
    }

    [TestMethod]
    [DataRow(AuthError.EmailTaken, StatusCodes.Status409Conflict, "Email is already registered.", DisplayName = "Email taken")]
    [DataRow(AuthError.UsernameTaken, StatusCodes.Status409Conflict, "Username is already taken.", DisplayName = "Username taken")]
    [DataRow(AuthError.InvalidCredentials, StatusCodes.Status500InternalServerError, null, DisplayName = "Unexpected error")]
    public async Task Signup_Failure_ReturnsMatchingProblem(AuthError error, int expectedStatus, string? expectedDetail)
    {
        _auth.SignupAsync(Arg.Any<SignupRequest>(), Arg.Any<CancellationToken>()).Returns(AuthResult.Fail(error));

        var result = await CreateSut().Signup(new SignupRequest(), CancellationToken.None);

        TestData.AssertProblem(result, expectedStatus, expectedDetail);
    }

    [TestMethod]
    public async Task Login_Success_Returns200WithAuthResponse()
    {
        _auth.LoginAsync(Arg.Any<LoginRequest>(), Arg.Any<CancellationToken>()).Returns(AuthResult.Success(Response));

        var result = await CreateSut().Login(new LoginRequest { Email = "user1@ritehts.local", Password = "Password123!" }, CancellationToken.None);

        var ok = Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.AreSame(Response, ok.Value);
    }

    [TestMethod]
    public async Task Login_InvalidCredentials_Returns401Problem()
    {
        _auth.LoginAsync(Arg.Any<LoginRequest>(), Arg.Any<CancellationToken>()).Returns(AuthResult.Fail(AuthError.InvalidCredentials));

        var result = await CreateSut().Login(new LoginRequest { Email = "user1@ritehts.local", Password = "nope" }, CancellationToken.None);

        TestData.AssertProblem(result, StatusCodes.Status401Unauthorized, "Invalid email or password.");
    }

    [TestMethod]
    public void Me_SignedInStaffMember_BuildsUserFromTokenClaims()
    {
        var userId = Guid.NewGuid();
        var it = Guid.NewGuid();
        var electrical = Guid.NewGuid();
        var principal = TestData.Principal(userId,
            new Claim(JwtRegisteredClaimNames.Email, "multi@ritehts.local"),
            new Claim(JwtRegisteredClaimNames.UniqueName, "multi"),
            new Claim(AppClaims.Role, AppRoles.Serviceman),
            new Claim(AppClaims.Role, AppRoles.DepartamentLead),
            new Claim(AppClaims.DepartementId, it.ToString()),
            new Claim(AppClaims.DepartementId, electrical.ToString()));
        var sut = TestData.SignedIn(new AuthController(_auth), principal);

        var me = sut.Me().Value;

        Assert.IsNotNull(me);
        Assert.AreEqual(userId, me.Id);
        Assert.AreEqual("multi@ritehts.local", me.Email);
        Assert.AreEqual("multi", me.Username);
        CollectionAssert.AreEqual(new[] { AppRoles.Serviceman, AppRoles.DepartamentLead }, me.Roles.ToArray());
        CollectionAssert.AreEqual(new[] { it, electrical }, me.DepartementIds.ToArray());
    }
}
