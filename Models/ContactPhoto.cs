namespace HncContacts.Models;

public sealed class ContactPhoto
{
    public int ContactId { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public byte[] Content { get; set; } = [];
    public DateTime UpdatedAtUtc { get; set; }
    public Contact Contact { get; set; } = null!;
}
