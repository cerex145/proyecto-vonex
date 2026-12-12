using HncContacts.Data;
using HncContacts.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HncContacts.Pages.Contacts;

public sealed class IndexModel(ApplicationDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true, Name = "q")]
    public string? Q { get; set; }

    [BindProperty(SupportsGet = true, Name = "category")]
    public ContactCategory? Category { get; set; }

    public IReadOnlyList<ContactView> Contacts { get; private set; } = [];
    public bool HasFilters => !string.IsNullOrWhiteSpace(Q) || Category.HasValue || !ModelState.IsValid;

    [TempData]
    public string? StatusMessage { get; set; }

    public async Task OnGetAsync()
    {
        if (!ModelState.IsValid)
        {
            return;
        }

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

        Contacts = await ContactView.Project(query
                .OrderBy(contact => contact.LastNames)
                .ThenBy(contact => contact.FirstNames)
                .ThenBy(contact => contact.Id))
            .AsSplitQuery()
            .ToListAsync(HttpContext.RequestAborted);
    }
}
