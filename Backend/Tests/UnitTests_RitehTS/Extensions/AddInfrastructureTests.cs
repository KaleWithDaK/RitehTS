using Identity_RitehTS.Entities;
using Identity_RitehTS.Interfaces;
using Infrastructure_RitehTS;
using Infrastructure_RitehTS.Contracts.Interfaces;
using Infrastructure_RitehTS.Repositories;
using Infrastructure_RitehTS.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ticket_RitehTS.Interfaces;

namespace UnitTests_RitehTS.Extensions;

[TestClass]
public sealed class AddInfrastructureTests
{
    private const string ConnectionString = "Host=localhost;Port=5433;Database=riteh;Username=riteh;Password=unused";

    private static IConfiguration Configuration(string? connectionString = ConnectionString, string jwtKey = "unit-test-signing-key-that-is-long-enough") =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = connectionString,
            ["Jwt:Issuer"] = "RitehTS",
            ["Jwt:Audience"] = "RitehTS",
            ["Jwt:Key"] = jwtKey,
            ["Jwt:ExpiresInMinutes"] = "45"
        }).Build();

    private static ServiceProvider BuildProvider(IConfiguration configuration) =>
        new ServiceCollection().AddInfrastructure(configuration).BuildServiceProvider(validateScopes: true);

    [TestMethod]
    [DataRow(null, DisplayName = "Missing connection string")]
    [DataRow("", DisplayName = "Empty connection string")]
    [DataRow("   ", DisplayName = "Whitespace connection string")]
    public void AddInfrastructure_NoConnectionString_Throws(string? connectionString)
    {
        var ex = Assert.ThrowsExactly<InvalidOperationException>(
            () => new ServiceCollection().AddInfrastructure(Configuration(connectionString)));

        Assert.Contains("ConnectionStrings:Default", ex.Message);
    }

    [TestMethod]
    public void AddInfrastructure_ValidConfiguration_RegistersApplicationServices()
    {
        using var provider = BuildProvider(Configuration());
        using var scope = provider.CreateScope();
        var services = scope.ServiceProvider;

        Assert.IsInstanceOfType<AuthService>(services.GetRequiredService<IAuthService>());
        Assert.IsInstanceOfType<TicketService>(services.GetRequiredService<ITicketService>());
        Assert.IsInstanceOfType<JwtTokenService>(services.GetRequiredService<ITokenService>());
        Assert.IsInstanceOfType<UserRepository>(services.GetRequiredService<IUserRepository>());
        Assert.IsInstanceOfType<RoleRepository>(services.GetRequiredService<IRoleRepository>());
        Assert.IsInstanceOfType<TicketRepository>(services.GetRequiredService<ITicketRepository>());
        Assert.IsInstanceOfType<PasswordHasher<User>>(services.GetRequiredService<IPasswordHasher<User>>());
        Assert.AreSame(TimeProvider.System, services.GetRequiredService<TimeProvider>());
    }

    [TestMethod]
    public void AddInfrastructure_BindsJwtSection()
    {
        using var provider = BuildProvider(Configuration());

        var jwt = provider.GetRequiredService<IOptions<JwtOptions>>().Value;

        Assert.AreEqual("RitehTS", jwt.Issuer);
        Assert.AreEqual("unit-test-signing-key-that-is-long-enough", jwt.Key);
        Assert.AreEqual(45, jwt.ExpiresInMinutes);
    }

    [TestMethod]
    public void AddInfrastructure_JwtKeyTooShort_FailsOptionsValidation()
    {
        using var provider = BuildProvider(Configuration(jwtKey: "too-short"));

        var ex = Assert.ThrowsExactly<OptionsValidationException>(
            () => _ = provider.GetRequiredService<IOptions<JwtOptions>>().Value);

        Assert.Contains(nameof(JwtOptions.Key), ex.Message);
    }
}
