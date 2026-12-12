using HncContacts.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HncContacts.Pages.Contacts;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PhotoModel(ApplicationDbContext db) : PageModel
{
    public async Task<IActionResult> OnGetAsync([FromRoute] int id)
    {
        var photo = await db.ContactPhotos.AsNoTracking()
            .Where(photo => photo.ContactId == id)
            .Select(photo => new { photo.Content, photo.ContentType })
            .SingleOrDefaultAsync(HttpContext.RequestAborted);
        if (photo is null)
        {
            return NotFound();
        }

        Response.Headers.XContentTypeOptions = "nosniff";
        return File(photo.Content, photo.ContentType);
    }
}
