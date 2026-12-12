using HncContacts.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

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
        var contact = Input.ToContact(ModelState);
        var photo = await PhotoUpload.ReadAsync(Input.Photo, required: true, ModelState, HttpContext.RequestAborted);
        if (contact is null || photo is null)
        {
            return Page();
        }

        contact.Photo = photo;
        db.Contacts.Add(contact);
        return await ContactChanges.TrySaveAsync(db, ModelState, HttpContext.RequestAborted)
            ? RedirectToPage("./Details", new { id = contact.Id })
            : Page();
    }
}
