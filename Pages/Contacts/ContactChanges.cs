using HncContacts.Data;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace HncContacts.Pages.Contacts;

internal static class ContactChanges
{
    internal static async Task<bool> TrySaveAsync(
        ApplicationDbContext db, ModelStateDictionary modelState, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 } sqlite
            && sqlite.Message.Contains("Contacts.Dni", StringComparison.Ordinal))
        {
            modelState.AddModelError("Input.Dni", "Ya existe un contacto con este DNI.");
            return false;
        }
    }
}
