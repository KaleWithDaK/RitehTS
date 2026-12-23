using Identity_RitehTS.Entities;
using Infrastructure_RitehTS.Contracts.Auth;
using UnitTests_RitehTS.TestSupport;

namespace UnitTests_RitehTS.Auth;

[TestClass]
public sealed class AppRolesTests
{
    [TestMethod]
    public void Constants_MatchTheNamesUsedInTokensAndAuthorizeAttributes()
    {
        Assert.AreEqual("DepartamentLead", AppRoles.DepartamentLead);
        Assert.AreEqual("Serviceman", AppRoles.Serviceman);
        Assert.AreEqual("SuperAdmin", AppRoles.SuperAdmin);
        Assert.AreEqual("InstitutionHead", AppRoles.InstitutionHead);
        Assert.AreEqual("User", AppRoles.User);
    }

    [TestMethod]
    public void For_UserWithoutRoleRows_ReturnsRegularUserRole()
    {
        var roles = AppRoles.For(TestData.NewUser("user1"));

        CollectionAssert.AreEqual(new[] { AppRoles.User }, roles.ToArray());
    }

    [TestMethod]
    [DataRow(SystemRole.SuperAdmin, "SuperAdmin", DisplayName = "Super admin")]
    [DataRow(SystemRole.InstitutionHead, "InstitutionHead", DisplayName = "Institution head")]
    public void For_SystemRole_ReplacesRegularUserRole(SystemRole systemRole, string expected)
    {
        var user = TestData.NewUser("management");
        user.SystemRole = systemRole;

        CollectionAssert.AreEqual(new[] { expected }, AppRoles.For(user).ToArray());
    }

    [TestMethod]
    public void For_SameRoleInTwoDepartements_ReturnsRoleOnce()
    {
        var user = TestData.NewUser("serviceman");
        TestData.AddRole(user, TestData.NewDepartement("IT Support"), RoleType.Serviceman);
        TestData.AddRole(user, TestData.NewDepartement("Electrical"), RoleType.Serviceman);

        var roles = AppRoles.For(user);

        CollectionAssert.AreEqual(new[] { AppRoles.Serviceman }, roles.ToArray());
    }

    [TestMethod]
    public void For_LeadAndServicemanRoles_ReturnsBothWithoutRegularUserRole()
    {
        var user = TestData.NewUser("both");
        TestData.AddRole(user, TestData.NewDepartement("IT Support"), RoleType.DepartamentLead);
        TestData.AddRole(user, TestData.NewDepartement("Facilities"), RoleType.Serviceman);

        var roles = AppRoles.For(user);

        CollectionAssert.AreEquivalent(new[] { AppRoles.DepartamentLead, AppRoles.Serviceman }, roles.ToArray());
    }
}
