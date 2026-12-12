using HncContacts.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HncContacts.Pages.Contacts;

public sealed class DetailsModel(ApplicationDbContext db) : PageModel
{
    public ContactView? Contact { get; private set; }
    public bool HasPhoto { get; private set; }

    public async Task<IActionResult> OnGetAsync([FromRoute] int id)
    {
        var cancellationToken = HttpContext.RequestAborted;
        Contact = await ContactView.FindAsync(db.Contacts, id, cancellationToken);
        if (Contact is null)
        {
            return NotFound();
        }
        HasPhoto = await db.ContactPhotos.AnyAsync(photo => photo.ContactId == id, cancellationToken);
        return Page();
    }
}
