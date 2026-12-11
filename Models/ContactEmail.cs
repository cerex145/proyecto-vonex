namespace HncContacts.Models;

public sealed class ContactEmail
{
    public int Id { get; set; }
    public int ContactId { get; set; }
    public string Address { get; set; } = string.Empty;
    public string NormalizedAddress { get; set; } = string.Empty;
    public Contact Contact { get; set; } = null!;
}
