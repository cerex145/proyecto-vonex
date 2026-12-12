using HncContacts.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HncContacts.Pages.Contacts;

public sealed class DetailsModel(ApplicationDbContext db) : PageModel
{
    public ContactView? Contact { get; private set; }

    public async Task<IActionResult> OnGetAsync([FromRoute] int id)
    {
        Contact = await ContactView.FindAsync(db.Contacts, id, HttpContext.RequestAborted);
        return Contact is null ? NotFound() : Page();
    }
}
