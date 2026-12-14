namespace Identity_RitehTS.Entities;

public class Role
{
    public Guid RoleId { get; set; }
    public Guid UserId { get; set; }
    public Guid DepartementId { get; set; }
    public RoleType RoleType { get; set; }

    public User User { get; set; } = null!;
    public Departement Departement { get; set; } = null!;
}
