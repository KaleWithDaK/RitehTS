using Identity_RitehTS.Entities;
using Identity_RitehTS.Interfaces;
using Infrastructure_RitehTS.Contracts.Auth;
using Infrastructure_RitehTS.Contracts.Interfaces;
using Infrastructure_RitehTS.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using UnitTests_RitehTS.TestSupport;

namespace UnitTests_RitehTS.Auth;

[TestClass]
public sealed class AuthServiceTests
{
    private static readonly DateTime TokenExpiry = TestData.Now.UtcDateTime.AddHours(1);

    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly PasswordHasher<User> _hasher = new();
    private readonly FakeTimeProvider _time = new(TestData.Now);

    public AuthServiceTests()
    {
        _tokens.CreateToken(Arg.Any<User>()).Returns(new AccessToken("signed-token", TokenExpiry));
    }

    private AuthService CreateSut(IPasswordHasher<User>? hasher = null) =>
        new(_users, hasher ?? _hasher, _tokens, _time);

    [TestMethod]
    public async Task SignupAsync_NewUser_NormalizesInputHashesPasswordAndPersists()
    {
        var request = new SignupRequest { Email = "  New.Person@Example.COM ", Username = "  newperson ", Password = "SuperSecret1" };
        User? added = null;
        _users.Add(Arg.Do<User>(u => added = u));

        var result = await CreateSut().SignupAsync(request);

        Assert.IsTrue(result.Succeeded);
        Assert.IsNotNull(added);
        Assert.AreEqual("new.person@example.com", added.Email);
        Assert.AreEqual("newperson", added.Username);
        Assert.AreEqual(TestData.Now.UtcDateTime, added.CreatedAt);
        Assert.AreNotEqual("SuperSecret1", added.PasswordHash);
        Assert.AreEqual(PasswordVerificationResult.Success, _hasher.VerifyHashedPassword(added, added.PasswordHash, "SuperSecret1"));
        await _users.Received(1).EmailExistsAsync("new.person@example.com", Arg.Any<CancellationToken>());
        await _users.Received(1).UsernameExistsAsync("newperson", Arg.Any<CancellationToken>());
        await _users.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task SignupAsync_NewUser_ReturnsTokenAndRegularUserRole()
    {
        var request = new SignupRequest { Email = "someone@ritehts.local", Username = "someone", Password = "SuperSecret1" };

        var result = await CreateSut().SignupAsync(request);

        Assert.AreEqual(AuthError.None, result.Error);
        Assert.IsNotNull(result.Response);
        Assert.AreEqual("signed-token", result.Response.AccessToken);
        Assert.AreEqual(TokenExpiry, result.Response.ExpiresAt);
        Assert.AreEqual("someone", result.Response.User.Username);
        CollectionAssert.AreEqual(new[] { AppRoles.User }, result.Response.User.Roles.ToArray());
        Assert.IsEmpty(result.Response.User.DepartementIds);
    }

    [TestMethod]
    public async Task SignupAsync_EmailAlreadyRegistered_ReturnsEmailTakenWithoutSaving()
    {
        _users.EmailExistsAsync("taken@ritehts.local", Arg.Any<CancellationToken>()).Returns(true);
        var request = new SignupRequest { Email = "Taken@RitehTS.local", Username = "fresh", Password = "SuperSecret1" };

        var result = await CreateSut().SignupAsync(request);

        Assert.AreEqual(AuthError.EmailTaken, result.Error);
        Assert.IsFalse(result.Succeeded);
        Assert.IsNull(result.Response);
        // The email check comes first, so the username is never looked up.
        await _users.DidNotReceive().UsernameExistsAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        _users.DidNotReceive().Add(Arg.Any<User>());
        _tokens.DidNotReceive().CreateToken(Arg.Any<User>());
    }

    [TestMethod]
    public async Task SignupAsync_UsernameAlreadyTaken_ReturnsUsernameTakenWithoutSaving()
    {
        _users.UsernameExistsAsync("it_lead", Arg.Any<CancellationToken>()).Returns(true);
        var request = new SignupRequest { Email = "fresh@ritehts.local", Username = " it_lead ", Password = "SuperSecret1" };

        var result = await CreateSut().SignupAsync(request);

        Assert.AreEqual(AuthError.UsernameTaken, result.Error);
        Assert.IsNull(result.Response);
        _users.DidNotReceive().Add(Arg.Any<User>());
        await _users.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task LoginAsync_UnknownOrDeletedEmail_ReturnsInvalidCredentials()
    {
        _users.GetActiveByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((User?)null);

        var result = await CreateSut().LoginAsync(new LoginRequest { Email = "ghost@ritehts.local", Password = "Password123!" });

        Assert.AreEqual(AuthError.InvalidCredentials, result.Error);
        Assert.IsNull(result.Response);
        _tokens.DidNotReceive().CreateToken(Arg.Any<User>());
    }

    [TestMethod]
    public async Task LoginAsync_WrongPassword_ReturnsInvalidCredentials()
    {
        var user = TestData.NewUser("user1");
        user.PasswordHash = _hasher.HashPassword(user, "CorrectPassword1");
        _users.GetActiveByEmailAsync(user.Email, Arg.Any<CancellationToken>()).Returns(user);

        var result = await CreateSut().LoginAsync(new LoginRequest { Email = user.Email, Password = "WrongPassword1" });

        Assert.AreEqual(AuthError.InvalidCredentials, result.Error);
        _tokens.DidNotReceive().CreateToken(Arg.Any<User>());
        await _users.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task LoginAsync_CorrectPassword_LooksUpNormalizedEmailAndReturnsRolesAndDepartements()
    {
        var it = TestData.NewDepartement("IT Support");
        var user = TestData.NewUser("it_serviceman1");
        TestData.AddRole(user, it, RoleType.Serviceman);
        user.PasswordHash = _hasher.HashPassword(user, "Password123!");
        _users.GetActiveByEmailAsync("it_serviceman1@ritehts.local", Arg.Any<CancellationToken>()).Returns(user);

        var result = await CreateSut().LoginAsync(new LoginRequest { Email = "  IT_Serviceman1@RitehTS.local ", Password = "Password123!" });

        Assert.IsTrue(result.Succeeded);
        Assert.IsNotNull(result.Response);
        Assert.AreEqual("signed-token", result.Response.AccessToken);
        Assert.AreEqual(user.UserId, result.Response.User.Id);
        CollectionAssert.AreEqual(new[] { AppRoles.Serviceman }, result.Response.User.Roles.ToArray());
        CollectionAssert.AreEqual(new[] { it.DepartementId }, result.Response.User.DepartementIds.ToArray());
        _tokens.Received(1).CreateToken(user);
        // A current hash is not rewritten.
        await _users.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task LoginAsync_HashNeedsRehash_StoresNewHashAndSaves()
    {
        var user = TestData.NewUser("user2");
        user.PasswordHash = "old-format-hash";
        _users.GetActiveByEmailAsync(user.Email, Arg.Any<CancellationToken>()).Returns(user);
        var hasher = Substitute.For<IPasswordHasher<User>>();
        hasher.VerifyHashedPassword(user, "old-format-hash", "Password123!").Returns(PasswordVerificationResult.SuccessRehashNeeded);
        hasher.HashPassword(user, "Password123!").Returns("new-format-hash");

        var result = await CreateSut(hasher).LoginAsync(new LoginRequest { Email = user.Email, Password = "Password123!" });

        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual("new-format-hash", user.PasswordHash);
        await _users.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
