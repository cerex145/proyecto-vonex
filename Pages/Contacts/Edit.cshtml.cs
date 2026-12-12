using System.Security.Claims;
using HncContacts.Data;
using HncContacts.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HncContacts.Pages.Contacts;

[RequestSizeLimit(PhotoUpload.MaximumRequestBytes)]
public sealed class EditModel(ApplicationDbContext db) : PageModel
{
    public int ContactId { get; private set; }
    public bool HasPhoto { get; private set; }

    [BindProperty]
    public ContactInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync([FromRoute] int id)
    {
        var contact = await ContactView.FindAsync(db.Contacts, id, HttpContext.RequestAborted);
        if (contact is null)
        {
            return NotFound();
        }

        ContactId = id;
        HasPhoto = await db.ContactPhotos.AnyAsync(photo => photo.ContactId == id, HttpContext.RequestAborted);
        Input = new ContactInput
        {
            FirstNames = contact.FirstNames,
            LastNames = contact.LastNames,
            Dni = contact.Dni,
            Category = contact.Category,
            Phones = [.. contact.Phones],
            Emails = [.. contact.Emails]
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync([FromRoute] int id)
    {
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(actorId))
        {
            return Forbid();
        }
        ContactId = id;
        var cancellationToken = HttpContext.RequestAborted;
        var changes = Input.ToContact(ModelState);
        var replacement = await PhotoUpload.ReadAsync(Input.Photo, required: false, ModelState, cancellationToken);
        if (changes is null || !ModelState.IsValid)
        {
            return await RedisplayAsync(id, cancellationToken);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var contact = await db.Contacts.Include(contact => contact.Phones)
            .Include(contact => contact.Emails)
            .AsSplitQuery()
            .SingleOrDefaultAsync(contact => contact.Id == id, cancellationToken);
        if (contact is null)
        {
            return NotFound();
        }

        contact.FirstNames = changes.FirstNames;
        contact.LastNames = changes.LastNames;
        contact.Dni = changes.Dni;
        contact.Category = changes.Category;
        ApplyPhones(contact, changes.Phones);
        ApplyEmails(contact, changes.Emails);
        if (replacement is not null)
        {
            var photo = await db.ContactPhotos.FindAsync([id], cancellationToken);
            if (photo is null)
            {
                contact.Photo = replacement;
            }
            else
            {
                photo.Content = replacement.Content;
                photo.ContentType = replacement.ContentType;
                photo.UpdatedAtUtc = replacement.UpdatedAtUtc;
            }
        }

        ContactChanges.RecordEvent(db, actorId, id, "Edit");
        if (!await ContactChanges.TrySaveAsync(db, ModelState, cancellationToken))
        {
            return await RedisplayAsync(id, cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        return RedirectToPage("./Details", new { id });
    }

    private async Task<IActionResult> RedisplayAsync(int id, CancellationToken cancellationToken)
    {
        var hasPhoto = await db.Contacts.Where(contact => contact.Id == id)
            .Select(contact => (bool?)(contact.Photo != null)).SingleOrDefaultAsync(cancellationToken);
        if (hasPhoto is null)
        {
            return NotFound();
        }
        HasPhoto = hasPhoto.Value;
        return Page();
    }

    private static void ApplyPhones(Contact contact, ICollection<ContactPhone> changes)
    {
        var pending = changes.ToDictionary(phone => phone.NormalizedNumber, StringComparer.Ordinal);
        foreach (var phone in contact.Phones.ToArray())
        {
            if (pending.Remove(phone.NormalizedNumber, out var update))
            {
                phone.Number = update.Number;
            }
            else
            {
                contact.Phones.Remove(phone);
            }
        }
        foreach (var phone in pending.Values)
        {
            contact.Phones.Add(phone);
        }
    }

    private static void ApplyEmails(Contact contact, ICollection<ContactEmail> changes)
    {
        var pending = changes.ToDictionary(email => email.NormalizedAddress, StringComparer.Ordinal);
        foreach (var email in contact.Emails.ToArray())
        {
            if (pending.Remove(email.NormalizedAddress, out var update))
            {
                email.Address = update.Address;
            }
            else
            {
                contact.Emails.Remove(email);
            }
        }
        foreach (var email in pending.Values)
        {
            contact.Emails.Add(email);
        }
    }
}
