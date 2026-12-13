using HncContacts.Data;
using HncContacts.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HncContacts.Pages.Contacts;

public sealed class IndexModel(ApplicationDbContext db) : PageModel
{
    public const int PageSize = 20;

    [BindProperty(SupportsGet = true, Name = "q")]
    public string? Q { get; set; }

    [BindProperty(SupportsGet = true, Name = "category")]
    public ContactCategory? Category { get; set; }

    public IReadOnlyList<ContactView> Contacts { get; private set; } = [];
    public int CurrentPage { get; private set; } = 1;
    public int TotalPages { get; private set; } = 1;
    public int TotalContacts { get; private set; }
    public int FirstResult => TotalContacts == 0 ? 0 : (int)((CurrentPage - 1L) * PageSize + 1);
    public int LastResult => (int)Math.Min((long)CurrentPage * PageSize, TotalContacts);
    public string? CategoryLabel => Category switch
    {
        ContactCategory.Client => "Cliente",
        ContactCategory.Provider => "Proveedor",
        ContactCategory.Both => "Ambos",
        _ => null
    };
    public bool HasFilters => !string.IsNullOrWhiteSpace(Q) || Category.HasValue || !ModelState.IsValid;

    [TempData]
    public string? StatusMessage { get; set; }

    public async Task OnGetAsync([FromQuery(Name = "p")] int requestedPage = 1)
    {
        if (!ModelState.IsValid)
        {
            return;
        }

        var cancellationToken = HttpContext.RequestAborted;
        var query = db.Contacts.AsNoTracking();
        if (Category is { } category)
        {
            query = query.Where(contact => contact.Category == category
                || (category == ContactCategory.Client || category == ContactCategory.Provider)
                    && contact.Category == ContactCategory.Both);
        }

        if (Q?.Trim() is { Length: > 0 } text)
        {
            var term = text.ToLowerInvariant();
            var literal = text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            var namePattern = $"%{literal}%";
            query = query.Where(contact =>
                EF.Functions.Like(contact.FirstNames + " " + contact.LastNames, namePattern, "\\")
                || contact.Dni.Contains(term)
                || contact.Phones.Any(phone => phone.Number.Contains(term) || phone.NormalizedNumber.Contains(term))
                || contact.Emails.Any(email => email.NormalizedAddress.Contains(term)));
        }

        TotalContacts = await query.CountAsync(cancellationToken);
        TotalPages = Math.Max(1, (int)((TotalContacts + (long)PageSize - 1) / PageSize));
        CurrentPage = Math.Clamp(requestedPage, 1, TotalPages);

        Contacts = await ContactView.Project(query
                .OrderBy(contact => contact.LastNames)
                .ThenBy(contact => contact.FirstNames)
                .ThenBy(contact => contact.Id)
                .Skip((CurrentPage - 1) * PageSize)
                .Take(PageSize))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
    }
}
