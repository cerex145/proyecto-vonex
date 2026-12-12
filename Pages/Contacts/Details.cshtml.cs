using HncContacts.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HncContacts.Pages.Contacts;

public sealed class DetailsModel(ApplicationDbContext db) : PageModel
{
    public ContactView? Contact { get; private set; }
    public bool HasPhoto { get; private set; }
    public bool HasSharedMedia { get; private set; }

    public async Task<IActionResult> OnGetAsync([FromRoute] int id)
    {
        var cancellationToken = HttpContext.RequestAborted;
        Contact = await ContactView.FindAsync(db.Contacts, id, cancellationToken);
        if (Contact is null)
        {
            return NotFound();
        }
        HasPhoto = await db.ContactPhotos.AnyAsync(photo => photo.ContactId == id, cancellationToken);
        HasSharedMedia = await db.ContactPhones.AnyAsync(phone => phone.ContactId == id
                && db.ContactPhones.Any(other => other.ContactId != id
                    && other.NormalizedNumber == phone.NormalizedNumber), cancellationToken)
            || await db.ContactEmails.AnyAsync(email => email.ContactId == id
                && db.ContactEmails.Any(other => other.ContactId != id
                    && other.NormalizedAddress == email.NormalizedAddress), cancellationToken);
        return Page();
    }
}
