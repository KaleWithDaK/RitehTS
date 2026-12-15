using System.Security.Claims;
using API_RitehTS.Extensions;
using Identity_RitehTS.Entities;
using Infrastructure_RitehTS.Contracts.Auth;
using Infrastructure_RitehTS.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using UnitTests_RitehTS.TestSupport;

namespace UnitTests_RitehTS.Extensions;

/// <summary>Tokens issued by JwtTokenService must be accepted by the bearer setup in AddJwtAuthentication.</summary>
[TestClass]
public sealed class JwtAuthenticationTests
{
    private static readonly JwtOptions Jwt = new()
    {
        Issuer = "RitehTS",
        Audience = "RitehTS",
        Key = "unit-test-signing-key-that-is-long-enough-for-hs256",
        ExpiresInMinutes = 60
    };

    private static JwtBearerOptions ConfiguredBearer()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Options.Create(Jwt));
        services.AddJwtAuthentication();
        return services.BuildServiceProvider()
            .GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);
    }

    private static string IssueToken(User user, JwtOptions? options = null, DateTimeOffset? issuedAt = null) =>
        new JwtTokenService(Options.Create(options ?? Jwt), new FakeTimeProvider(issuedAt ?? DateTimeOffset.UtcNow))
            .CreateToken(user).Token;

    private static Task<TokenValidationResult> Validate(string token) =>
        new JsonWebTokenHandler().ValidateTokenAsync(token, ConfiguredBearer().TokenValidationParameters);

    [TestMethod]
    public void AddJwtAuthentication_ConfiguresStrictValidationAndShortClaimNames()
    {
        var bearer = ConfiguredBearer();
        var parameters = bearer.TokenValidationParameters;

        Assert.IsFalse(bearer.MapInboundClaims);
        Assert.IsTrue(parameters.ValidateIssuer);
        Assert.IsTrue(parameters.ValidateAudience);
        Assert.IsTrue(parameters.ValidateLifetime);
        Assert.IsTrue(parameters.ValidateIssuerSigningKey);
        Assert.AreEqual(TimeSpan.FromSeconds(30), parameters.ClockSkew);
        Assert.AreEqual(JwtRegisteredClaimNames.UniqueName, parameters.NameClaimType);
        Assert.AreEqual(AppClaims.Role, parameters.RoleClaimType);
    }

    [TestMethod]
    public async Task IssuedToken_IsAcceptedAndExposesNameAndRoles()
    {
        var user = TestData.NewUser("it_serviceman1");
        TestData.AddRole(user, TestData.NewDepartement("IT Support"), RoleType.Serviceman);

        var result = await Validate(IssueToken(user));

        Assert.IsTrue(result.IsValid, result.Exception?.Message);
        var principal = new ClaimsPrincipal(result.ClaimsIdentity);
        Assert.AreEqual("it_serviceman1", principal.Identity?.Name);
        Assert.IsTrue(principal.IsInRole(AppRoles.Serviceman));
        Assert.IsFalse(principal.IsInRole(AppRoles.DepartamentLead));
    }

    [TestMethod]
    [DataRow("issuer", DisplayName = "Wrong issuer")]
    [DataRow("audience", DisplayName = "Wrong audience")]
    [DataRow("key", DisplayName = "Wrong signing key")]
    public async Task TokenFromAnotherConfiguration_IsRejected(string differingSetting)
    {
        var other = new JwtOptions
        {
            Issuer = differingSetting == "issuer" ? "SomeoneElse" : Jwt.Issuer,
            Audience = differingSetting == "audience" ? "SomeoneElse" : Jwt.Audience,
            Key = differingSetting == "key" ? "another-signing-key-that-is-also-long-enough-x" : Jwt.Key,
            ExpiresInMinutes = Jwt.ExpiresInMinutes
        };

        var result = await Validate(IssueToken(TestData.NewUser("user1"), other));

        Assert.IsFalse(result.IsValid);
    }

    [TestMethod]
    [DataRow(10, true, DisplayName = "Expired 10 seconds ago is within the 30 second clock skew")]
    [DataRow(60, false, DisplayName = "Expired 60 seconds ago is rejected")]
    public async Task ExpiredToken_IsAcceptedOnlyWithinClockSkew(int expiredSecondsAgo, bool expectedValid)
    {
        var issuedAt = DateTimeOffset.UtcNow.AddMinutes(-Jwt.ExpiresInMinutes).AddSeconds(-expiredSecondsAgo);

        var result = await Validate(IssueToken(TestData.NewUser("user1"), issuedAt: issuedAt));

        Assert.AreEqual(expectedValid, result.IsValid, result.Exception?.Message);
        if (!expectedValid)
            Assert.IsInstanceOfType<SecurityTokenExpiredException>(result.Exception);
    }
}
