using System.Net.Mail;
using HncContacts.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace HncContacts.Pages.Contacts;

public sealed class ContactInput
{
    public string? FirstNames { get; set; }
    public string? LastNames { get; set; }
    public string? Dni { get; set; }
    public ContactCategory? Category { get; set; }
    public List<string?> Phones { get; set; } = [];
    public List<string?> Emails { get; set; } = [];
    public IFormFile? Photo { get; set; }

    internal Contact? ToContact(ModelStateDictionary modelState)
    {
        var firstNames = FirstNames?.Trim() ?? string.Empty;
        var lastNames = LastNames?.Trim() ?? string.Empty;
        var dni = Dni?.Trim() ?? string.Empty;
        if (firstNames.Length is 0 or > 100)
        {
            modelState.AddModelError("Input.FirstNames", "Ingresa nombres de hasta 100 caracteres.");
        }
        if (lastNames.Length is 0 or > 100)
        {
            modelState.AddModelError("Input.LastNames", "Ingresa apellidos de hasta 100 caracteres.");
        }
        if (dni.Length != 8 || !dni.All(char.IsAsciiDigit))
        {
            modelState.AddModelError("Input.Dni", "El DNI debe tener ocho dígitos del 0 al 9.");
        }
        if (Category is not { } category || !Enum.IsDefined(category))
        {
            modelState.AddModelError("Input.Category", "Selecciona Cliente, Proveedor o Ambos.");
        }

        var phones = ValidatePhones(modelState);
        var emails = ValidateEmails(modelState);
        return modelState.IsValid
            ? new Contact
            {
                FirstNames = firstNames,
                LastNames = lastNames,
                Dni = dni,
                Category = Category.GetValueOrDefault(),
                Phones = phones,
                Emails = emails
            }
            : null;
    }

    private List<ContactPhone> ValidatePhones(ModelStateDictionary modelState)
    {
        if (Phones.Count == 0)
        {
            modelState.AddModelError("Input.Phones", "Agrega al menos un teléfono.");
        }
        var phones = new List<ContactPhone>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < Phones.Count; index++)
        {
            var shown = Phones[index]?.Trim() ?? string.Empty;
            var national = shown.StartsWith("+51", StringComparison.Ordinal) ? shown[3..] : shown;
            var key = $"Input.Phones[{index}]";
            if (national.Length != 9 || national[0] != '9' || !national.All(char.IsAsciiDigit))
            {
                modelState.AddModelError(key, "Ingresa un móvil peruano de nueve dígitos iniciado en 9, con o sin +51.");
                continue;
            }

            var normalized = $"+51{national}";
            if (!seen.Add(normalized))
            {
                modelState.AddModelError(key, "Este teléfono ya está en la ficha.");
                continue;
            }
            phones.Add(new ContactPhone { Number = shown, NormalizedNumber = normalized });
        }
        return phones;
    }

    private List<ContactEmail> ValidateEmails(ModelStateDictionary modelState)
    {
        if (Emails.Count == 0)
        {
            modelState.AddModelError("Input.Emails", "Agrega al menos un correo.");
        }
        var emails = new List<ContactEmail>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < Emails.Count; index++)
        {
            var shown = Emails[index]?.Trim() ?? string.Empty;
            var key = $"Input.Emails[{index}]";
            if (shown.Length > 254 || shown.Any(char.IsWhiteSpace)
                || !MailAddress.TryCreate(shown, out var address) || address.Address != shown)
            {
                modelState.AddModelError(key, "Ingresa un correo válido de hasta 254 caracteres.");
                continue;
            }

            var normalized = shown.ToLowerInvariant();
            if (!seen.Add(normalized))
            {
                modelState.AddModelError(key, "Este correo ya está en la ficha.");
                continue;
            }
            emails.Add(new ContactEmail { Address = shown, NormalizedAddress = normalized });
        }
        return emails;
    }
}
