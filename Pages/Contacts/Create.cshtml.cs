using System.Security.Claims;
using HncContacts.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HncContacts.Pages.Contacts;

[RequestSizeLimit(PhotoUpload.MaximumRequestBytes)]
public sealed class CreateModel(ApplicationDbContext db) : PageModel
{
    [BindProperty]
    public ContactInput Input { get; set; } = new();

    public void OnGet()
    {
        Input.Phones.Add(string.Empty);
        Input.Emails.Add(string.Empty);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(actorId))
        {
            return Forbid();
        }
        var contact = Input.ToContact(ModelState);
        var cancellationToken = HttpContext.RequestAborted;
        var photo = await PhotoUpload.ReadAsync(Input.Photo, required: true, ModelState, cancellationToken);
        if (contact is null || photo is null)
        {
            return Page();
        }

        contact.Photo = photo;
        // SQLite assigns the contact ID before it can be recorded in the event.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Contacts.Add(contact);
        if (!await ContactChanges.TrySaveAsync(db, ModelState, cancellationToken))
        {
            return Page();
        }
        ContactChanges.RecordEvent(db, actorId, contact.Id, "Create");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return RedirectToPage("./Details", new { id = contact.Id });
    }
}
