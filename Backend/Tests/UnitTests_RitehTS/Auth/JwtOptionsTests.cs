using System.ComponentModel.DataAnnotations;
using System.Text;
using Infrastructure_RitehTS.Services;

namespace UnitTests_RitehTS.Auth;

[TestClass]
public sealed class JwtOptionsTests
{
    private const string ValidKey = "0123456789abcdef0123456789abcdef"; // exactly 32 characters

    private static JwtOptions Build(string? issuer = "RitehTS", string? audience = "RitehTS", string? key = ValidKey, int expiresInMinutes = 60) =>
        new() { Issuer = issuer!, Audience = audience!, Key = key!, ExpiresInMinutes = expiresInMinutes };

    private static string[] InvalidMembers(JwtOptions options)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(options, new ValidationContext(options), results, validateAllProperties: true);
        return results.SelectMany(r => r.MemberNames).ToArray();
    }

    [TestMethod]
    public void Validate_CompleteOptions_HasNoErrors()
    {
        Assert.IsEmpty(InvalidMembers(Build()));
    }

    [TestMethod]
    [DataRow(31, false, DisplayName = "Key of 31 characters is too short")]
    [DataRow(32, true, DisplayName = "Key of 32 characters is the minimum")]
    [DataRow(64, true, DisplayName = "Key of 64 characters is accepted")]
    public void Validate_KeyLength_EnforcesMinimumOf32(int length, bool expectedValid)
    {
        var invalid = InvalidMembers(Build(key: new string('k', length)));

        Assert.AreEqual(expectedValid, !invalid.Contains(nameof(JwtOptions.Key)));
    }

    [TestMethod]
    [DataRow(0, false, DisplayName = "0 minutes is below the range")]
    [DataRow(1, true, DisplayName = "1 minute is the lower bound")]
    [DataRow(1440, true, DisplayName = "1440 minutes is the upper bound")]
    [DataRow(1441, false, DisplayName = "1441 minutes is above the range")]
    public void Validate_ExpiresInMinutes_MustBeBetweenOneMinuteAndOneDay(int minutes, bool expectedValid)
    {
        var invalid = InvalidMembers(Build(expiresInMinutes: minutes));

        Assert.AreEqual(expectedValid, !invalid.Contains(nameof(JwtOptions.ExpiresInMinutes)));
    }

    [TestMethod]
    [DataRow(nameof(JwtOptions.Issuer), DisplayName = "Missing issuer")]
    [DataRow(nameof(JwtOptions.Audience), DisplayName = "Missing audience")]
    [DataRow(nameof(JwtOptions.Key), DisplayName = "Missing key")]
    public void Validate_MissingRequiredValue_ReportsThatMember(string member)
    {
        var options = member switch
        {
            nameof(JwtOptions.Issuer) => Build(issuer: ""),
            nameof(JwtOptions.Audience) => Build(audience: null),
            _ => Build(key: null)
        };

        CollectionAssert.Contains(InvalidMembers(options), member);
    }

    [TestMethod]
    public void CreateSigningKey_UsesUtf8BytesOfKey()
    {
        var options = Build(key: "ključ-za-potpisivanje-tokena-čćžšđ");

        var signingKey = options.CreateSigningKey();

        CollectionAssert.AreEqual(Encoding.UTF8.GetBytes("ključ-za-potpisivanje-tokena-čćžšđ"), signingKey.Key);
    }
}
