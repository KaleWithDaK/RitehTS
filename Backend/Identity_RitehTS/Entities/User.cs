namespace Identity_RitehTS.Entities;

public class User
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string Username { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public SystemRole? SystemRole { get; set; }

    public ICollection<Role> Roles { get; set; } = [];
}
