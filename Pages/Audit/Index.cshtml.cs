using HncContacts.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HncContacts.Pages.Audit;

[Authorize]
public sealed class IndexModel(ApplicationDbContext db) : PageModel
{
    private const int PageSize = 50;
    public IReadOnlyList<AuditEntry> Events { get; private set; } = [];
    public int CurrentPage { get; private set; }
    public int TotalPages { get; private set; }

    public async Task OnGetAsync([FromQuery(Name = "p")] int requestedPage = 1)
    {
        var cancellationToken = HttpContext.RequestAborted;
        var count = await db.AuditEvents.CountAsync(cancellationToken);
        TotalPages = Math.Max(1, (int)((count + PageSize - 1L) / PageSize));
        CurrentPage = Math.Clamp(requestedPage, 1, TotalPages);
        Events = await db.AuditEvents
            .OrderByDescending(entry => entry.OccurredAtUtc)
            .ThenByDescending(entry => entry.Id)
            .Skip((CurrentPage - 1) * PageSize)
            .Take(PageSize)
            .Select(entry => new AuditEntry(
                entry.Action, entry.OccurredAtUtc, entry.ContactIdReference, entry.ActorUserId))
            .ToListAsync(cancellationToken);
    }

    public sealed record AuditEntry(
        string Action, DateTime OccurredAtUtc, int ContactIdReference, string ActorUserId);
}
