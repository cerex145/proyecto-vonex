using HncContacts.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HncContacts.Pages.Contacts;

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
        var contact = Input.ToContact(ModelState);
        if (contact is null)
        {
            return Page();
        }

        db.Contacts.Add(contact);
        return await ContactChanges.TrySaveAsync(db, ModelState, HttpContext.RequestAborted)
            ? RedirectToPage("./Details", new { id = contact.Id })
            : Page();
    }
}
