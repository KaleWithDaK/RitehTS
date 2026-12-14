namespace Identity_RitehTS.Entities;

public class Departement
{
    public Guid DepartementId { get; set; }
    public string DepartementName { get; set; } = null!;
    public string DepartementEmail { get; set; } = null!;
    public int UnresolvedTicketAmount { get; set; }
    public int ResolvedTicketAmount { get; set; }

    public ICollection<Role> Roles { get; set; } = [];
}
