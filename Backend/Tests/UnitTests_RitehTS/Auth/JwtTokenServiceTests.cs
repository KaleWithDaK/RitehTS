using Identity_RitehTS.Entities;
using Infrastructure_RitehTS.Contracts.Auth;
using Infrastructure_RitehTS.Services;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using UnitTests_RitehTS.TestSupport;

namespace UnitTests_RitehTS.Auth;

[TestClass]
public sealed class JwtTokenServiceTests
{
    private static readonly JwtOptions Options = new()
    {
        Issuer = "RitehTS-Test",
        Audience = "RitehTS-Test-Clients",
        Key = "unit-test-signing-key-that-is-long-enough-for-hs256",
        ExpiresInMinutes = 90
    };

    private static JwtTokenService CreateSut(JwtOptions? options = null) =>
        new(Microsoft.Extensions.Options.Options.Create(options ?? Options), new FakeTimeProvider(TestData.Now));

    private static JsonWebToken Read(string token) => new JsonWebTokenHandler().ReadJsonWebToken(token);

    private static string[] ClaimValues(JsonWebToken token, string type) =>
        token.Claims.Where(c => c.Type == type).Select(c => c.Value).ToArray();

    [TestMethod]
    public void CreateToken_RegularUser_ContainsIdentityClaimsAndUserRole()
    {
        var user = TestData.NewUser("user1");

        var token = Read(CreateSut().CreateToken(user).Token);

        Assert.AreEqual(user.UserId.ToString(), token.Subject);
        Assert.AreEqual("user1@ritehts.local", token.GetClaim(JwtRegisteredClaimNames.Email).Value);
        Assert.AreEqual("user1", token.GetClaim(JwtRegisteredClaimNames.UniqueName).Value);
        Assert.IsTrue(Guid.TryParse(token.Id, out _), "jti should be a GUID");
        CollectionAssert.AreEqual(new[] { AppRoles.User }, ClaimValues(token, AppClaims.Role));
        Assert.IsEmpty(ClaimValues(token, AppClaims.DepartementId));
    }

    [TestMethod]
    public void CreateToken_UserWithSeveralRoles_EmitsEachDistinctRoleAndDepartement()
    {
        var it = TestData.NewDepartement("IT Support");
        var electrical = TestData.NewDepartement("Electrical");
        var facilities = TestData.NewDepartement("Facilities");
        var user = TestData.NewUser("multi");
        TestData.AddRole(user, it, RoleType.Serviceman);
        TestData.AddRole(user, electrical, RoleType.Serviceman);
        TestData.AddRole(user, facilities, RoleType.DepartamentLead);

        var token = Read(CreateSut().CreateToken(user).Token);

        CollectionAssert.AreEquivalent(
            new[] { AppRoles.Serviceman, AppRoles.DepartamentLead }, ClaimValues(token, AppClaims.Role));
        CollectionAssert.AreEquivalent(
            new[] { it.DepartementId.ToString(), electrical.DepartementId.ToString(), facilities.DepartementId.ToString() },
            ClaimValues(token, AppClaims.DepartementId));
        Assert.IsFalse(ClaimValues(token, AppClaims.Role).Contains(AppRoles.User));
    }

    [TestMethod]
    public void CreateToken_UsesIssuerAudienceAndLifetimeFromOptionsAndClock()
    {
        var accessToken = CreateSut().CreateToken(TestData.NewUser("user1"));
        var token = Read(accessToken.Token);

        var expectedExpiry = TestData.Now.UtcDateTime.AddMinutes(90);
        Assert.AreEqual("RitehTS-Test", token.Issuer);
        CollectionAssert.AreEqual(new[] { "RitehTS-Test-Clients" }, token.Audiences.ToArray());
        Assert.AreEqual(TestData.Now.UtcDateTime, token.IssuedAt);
        Assert.AreEqual(TestData.Now.UtcDateTime, token.ValidFrom);
        Assert.AreEqual(expectedExpiry, token.ValidTo);
        Assert.AreEqual(expectedExpiry, accessToken.ExpiresAt);
    }

    [TestMethod]
    public async Task CreateToken_IsSignedWithConfiguredKeyUsingHs256()
    {
        var tokenString = CreateSut().CreateToken(TestData.NewUser("user1")).Token;
        var handler = new JsonWebTokenHandler();
        TokenValidationParameters ParametersFor(string key) => new()
        {
            ValidIssuer = Options.Issuer,
            ValidAudience = Options.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(key)),
            ValidateLifetime = false
        };

        var withRightKey = await handler.ValidateTokenAsync(tokenString, ParametersFor(Options.Key));
        var withWrongKey = await handler.ValidateTokenAsync(tokenString, ParametersFor("a-completely-different-signing-key-of-enough-length"));

        Assert.AreEqual(SecurityAlgorithms.HmacSha256, Read(tokenString).Alg);
        Assert.IsTrue(withRightKey.IsValid, withRightKey.Exception?.Message);
        Assert.IsFalse(withWrongKey.IsValid);
    }

    [TestMethod]
    public void CreateToken_CalledTwice_UsesDifferentTokenIds()
    {
        var sut = CreateSut();
        var user = TestData.NewUser("user1");

        var first = Read(sut.CreateToken(user).Token);
        var second = Read(sut.CreateToken(user).Token);

        Assert.AreNotEqual(first.Id, second.Id);
    }
}
