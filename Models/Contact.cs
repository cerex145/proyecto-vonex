namespace HncContacts.Models;

public sealed class Contact
{
    public int Id { get; set; }
    public string Dni { get; set; } = string.Empty;
    public string FirstNames { get; set; } = string.Empty;
    public string LastNames { get; set; } = string.Empty;
    public ContactCategory Category { get; set; }
    public ICollection<ContactPhone> Phones { get; set; } = new List<ContactPhone>();
    public ICollection<ContactEmail> Emails { get; set; } = new List<ContactEmail>();
    public ContactPhoto? Photo { get; set; }
}
