using HncContacts.Data;
using HncContacts.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HncContacts.Pages.Contacts;

public sealed class EditModel(ApplicationDbContext db) : PageModel
{
    public int ContactId { get; private set; }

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
        ContactId = id;
        var cancellationToken = HttpContext.RequestAborted;
        var changes = Input.ToContact(ModelState);
        if (changes is null)
        {
            return await db.Contacts.AnyAsync(contact => contact.Id == id, cancellationToken) ? Page() : NotFound();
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

        if (!await ContactChanges.TrySaveAsync(db, ModelState, cancellationToken))
        {
            return Page();
        }
        await transaction.CommitAsync(cancellationToken);
        return RedirectToPage("./Details", new { id });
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
