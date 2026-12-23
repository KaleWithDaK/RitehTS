using Identity_RitehTS.Entities;

namespace Ticket_RitehTS.Entities;

public class Category
{
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = null!;
    public Guid? ParentCategoryId { get; set; }

    // The departement that handles these tickets. Null on groups such as "Office", which only hold subcategories.
    public Guid? DepartementId { get; set; }

    public Category? ParentCategory { get; set; }
    public Departement? Departement { get; set; }
}
