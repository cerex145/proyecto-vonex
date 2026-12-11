namespace HncContacts.Models;

public sealed class AuditEvent
{
    public int Id { get; set; }
    public string ActorUserId { get; set; } = string.Empty;
    public int ContactIdReference { get; set; }
    public string Action { get; set; } = string.Empty;
    public DateTime OccurredAtUtc { get; set; }
}
