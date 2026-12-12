using HncContacts.Models;
using Microsoft.EntityFrameworkCore;

namespace HncContacts.Pages.Contacts;

public sealed record ContactView(
    int Id,
    string FirstNames,
    string LastNames,
    string Dni,
    ContactCategory Category,
    IReadOnlyList<string> Phones,
    IReadOnlyList<string> Emails)
{
    internal static Task<ContactView?> FindAsync(
        IQueryable<Contact> contacts, int id, CancellationToken cancellationToken) =>
        Project(contacts.AsNoTracking().Where(contact => contact.Id == id))
            .AsSplitQuery()
            .SingleOrDefaultAsync(cancellationToken);

    internal static IQueryable<ContactView> Project(IQueryable<Contact> contacts) =>
        contacts.Select(contact => new ContactView(
            contact.Id,
            contact.FirstNames,
            contact.LastNames,
            contact.Dni,
            contact.Category,
            contact.Phones.OrderBy(phone => phone.Id).Select(phone => phone.Number).ToList(),
            contact.Emails.OrderBy(email => email.Id).Select(email => email.Address).ToList()));
}
