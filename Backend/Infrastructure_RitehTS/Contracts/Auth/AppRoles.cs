using Identity_RitehTS.Entities;

namespace Infrastructure_RitehTS.Contracts.Auth;

public static class AppRoles
{
    public const string DepartamentLead = nameof(RoleType.DepartamentLead);
    public const string Serviceman = nameof(RoleType.Serviceman);
    public const string SuperAdmin = nameof(SystemRole.SuperAdmin);
    public const string InstitutionHead = nameof(SystemRole.InstitutionHead);
    public const string User = "User";

    public static IReadOnlyList<string> For(Identity_RitehTS.Entities.User user)
    {
        var roles = user.Roles.Select(r => r.RoleType.ToString()).Distinct().ToList();
        if (user.SystemRole is { } systemRole)
            roles.Add(systemRole.ToString());
        return roles.Count > 0 ? roles : [User];
    }
}
