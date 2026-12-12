using HncContacts.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HncContacts.Pages.Contacts;

public sealed class DeleteModel(ApplicationDbContext db) : PageModel
{
    public ContactView? Contact { get; private set; }

    [TempData]
    public string? StatusMessage { get; set; }

    public async Task<IActionResult> OnGetAsync([FromRoute] int id)
    {
        Contact = await ContactView.FindAsync(db.Contacts, id, HttpContext.RequestAborted);
        return Contact is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostAsync([FromRoute] int id)
    {
        var deleted = await db.Contacts.Where(contact => contact.Id == id)
            .ExecuteDeleteAsync(HttpContext.RequestAborted);
        if (deleted == 0)
        {
            return NotFound();
        }

        StatusMessage = "Contacto eliminado.";
        return RedirectToPage("./Index");
    }
}
