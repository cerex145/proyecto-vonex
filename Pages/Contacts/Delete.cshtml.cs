using System.Security.Claims;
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
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(actorId))
        {
            return Forbid();
        }
        var cancellationToken = HttpContext.RequestAborted;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var deleted = await db.Contacts.Where(contact => contact.Id == id)
            .ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
        {
            return NotFound();
        }

        ContactChanges.RecordEvent(db, actorId, id, "Delete");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        StatusMessage = "Contacto eliminado.";
        return RedirectToPage("./Index");
    }
}
