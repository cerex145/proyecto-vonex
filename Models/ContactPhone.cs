namespace HncContacts.Models;

public sealed class ContactPhone
{
    public int Id { get; set; }
    public int ContactId { get; set; }
    public string Number { get; set; } = string.Empty;
    public string NormalizedNumber { get; set; } = string.Empty;
    public Contact Contact { get; set; } = null!;
}
