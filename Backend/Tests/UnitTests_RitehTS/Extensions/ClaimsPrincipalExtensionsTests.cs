using System.Security.Claims;
using API_RitehTS.Extensions;
using UnitTests_RitehTS.TestSupport;

namespace UnitTests_RitehTS.Extensions;

[TestClass]
public sealed class ClaimsPrincipalExtensionsTests
{
    [TestMethod]
    public void GetUserId_ReadsSubClaimRatherThanNameIdentifier()
    {
        var userId = Guid.NewGuid();
        var principal = TestData.Principal(userId, new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()));

        Assert.AreEqual(userId, principal.GetUserId());
    }
}
