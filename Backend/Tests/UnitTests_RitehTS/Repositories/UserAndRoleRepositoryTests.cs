using Identity_RitehTS.Entities;
using Infrastructure_RitehTS.Repositories;
using UnitTests_RitehTS.TestSupport;

namespace UnitTests_RitehTS.Repositories;

[TestClass]
public sealed class UserAndRoleRepositoryTests
{
    private readonly InMemoryDb _db = new();
    private readonly Departement _it = TestData.NewDepartement("IT Support");
    private readonly Departement _electrical = TestData.NewDepartement("Electrical");
    private readonly User _serviceman = TestData.NewUser("it_serviceman");
    private readonly User _deleted = TestData.NewUser("former_staff", deletedAt: TestData.Now.UtcDateTime.AddDays(-1));

    public UserAndRoleRepositoryTests()
    {
        TestData.AddRole(_serviceman, _it, RoleType.Serviceman);
        TestData.AddRole(_serviceman, _electrical, RoleType.Serviceman);
        TestData.AddRole(_deleted, _it, RoleType.Serviceman);
        _db.Seed(db =>
        {
            db.Departements.AddRange(_it, _electrical);
            db.Users.AddRange(_serviceman, _deleted, TestData.NewUser("someone_else"));
        });
    }

    [TestMethod]
    public async Task GetActiveByEmailAsync_ActiveUser_ReturnsUserWithRoles()
    {
        await using var context = _db.NewContext();

        var user = await new UserRepository(context).GetActiveByEmailAsync("it_serviceman@ritehts.local");

        Assert.IsNotNull(user);
        Assert.AreEqual(_serviceman.UserId, user.UserId);
        Assert.HasCount(2, user.Roles);
    }

    [TestMethod]
    public async Task GetActiveByEmailAsync_SoftDeletedUser_ReturnsNull()
    {
        await using var context = _db.NewContext();

        var user = await new UserRepository(context).GetActiveByEmailAsync("former_staff@ritehts.local");

        Assert.IsNull(user);
    }

    [TestMethod]
    public async Task EmailExistsAsync_SoftDeletedUser_StillCountsAsTaken()
    {
        await using var context = _db.NewContext();
        var repository = new UserRepository(context);

        Assert.IsTrue(await repository.EmailExistsAsync("former_staff@ritehts.local"));
        Assert.IsFalse(await repository.EmailExistsAsync("nobody@ritehts.local"));
    }

    [TestMethod]
    [DataRow("it_serviceman", true, DisplayName = "Same case")]
    [DataRow("IT_Serviceman", true, DisplayName = "Different case")]
    [DataRow("it_serviceman2", false, DisplayName = "Different name")]
    public async Task UsernameExistsAsync_ComparesCaseInsensitively(string username, bool expected)
    {
        await using var context = _db.NewContext();

        Assert.AreEqual(expected, await new UserRepository(context).UsernameExistsAsync(username));
    }

    [TestMethod]
    public async Task Add_ThenSaveChanges_PersistsUser()
    {
        var newUser = TestData.NewUser("newcomer");
        await using (var context = _db.NewContext())
        {
            var repository = new UserRepository(context);
            repository.Add(newUser);
            await repository.SaveChangesAsync();
        }

        await using var verify = _db.NewContext();
        Assert.IsTrue(await new UserRepository(verify).EmailExistsAsync("newcomer@ritehts.local"));
    }

    [TestMethod]
    public async Task GetDepartementIdsAsync_ReturnsOnlyDepartementsForTheRequestedRole()
    {
        await using var context = _db.NewContext();
        var repository = new RoleRepository(context);

        var asServiceman = await repository.GetDepartementIdsAsync(_serviceman.UserId, RoleType.Serviceman);
        var asLead = await repository.GetDepartementIdsAsync(_serviceman.UserId, RoleType.DepartamentLead);

        CollectionAssert.AreEquivalent(new[] { _it.DepartementId, _electrical.DepartementId }, asServiceman.ToArray());
        Assert.IsEmpty(asLead);
    }

    [TestMethod]
    public async Task IsActiveAsync_OnlyForExistingUsersWhoAreNotDeleted()
    {
        await using var context = _db.NewContext();
        var repository = new UserRepository(context);

        Assert.IsTrue(await repository.IsActiveAsync(_serviceman.UserId));
        Assert.IsFalse(await repository.IsActiveAsync(_deleted.UserId));
        Assert.IsFalse(await repository.IsActiveAsync(Guid.NewGuid()));
    }

    [TestMethod]
    public async Task GetSystemRoleAsync_IgnoresSoftDeletedUsers()
    {
        var admin = TestData.NewUser("admin");
        admin.SystemRole = SystemRole.SuperAdmin;
        var formerAdmin = TestData.NewUser("former_admin", deletedAt: TestData.Now.UtcDateTime);
        formerAdmin.SystemRole = SystemRole.SuperAdmin;
        _db.Seed(db => db.Users.AddRange(admin, formerAdmin));
        await using var context = _db.NewContext();
        var repository = new RoleRepository(context);

        Assert.AreEqual(SystemRole.SuperAdmin, await repository.GetSystemRoleAsync(admin.UserId));
        Assert.IsNull(await repository.GetSystemRoleAsync(_serviceman.UserId));
        Assert.IsNull(await repository.GetSystemRoleAsync(formerAdmin.UserId));
    }

    [TestMethod]
    public async Task GetDepartementIdsAsync_SoftDeletedUser_ReturnsNothing()
    {
        await using var context = _db.NewContext();

        var departements = await new RoleRepository(context).GetDepartementIdsAsync(_deleted.UserId, RoleType.Serviceman);

        Assert.IsEmpty(departements);
    }
}
