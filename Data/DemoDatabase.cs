using System.Globalization;
using HncContacts.Models;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace HncContacts.Data;

internal static class DemoDatabase
{
    internal const int Port = 7267;
    private static readonly (string FirstNames, string LastNames, ContactCategory Category)[] DirectoryEntries =
    [
        ("Taller", "Horizonte", ContactCategory.Provider),
        ("Estudio", "Brújula", ContactCategory.Client),
        ("Archivo", "Mirador", ContactCategory.Both),
        ("Librería", "Punto Norte", ContactCategory.Client),
        ("Imprenta", "Trama Azul", ContactCategory.Provider),
        ("Almacén", "Senda Clara", ContactCategory.Both),
        ("Muebles", "Patio Olivo", ContactCategory.Provider),
        ("Comercial", "Nube Marina", ContactCategory.Client),
        ("Cooperativa", "Ladera", ContactCategory.Both),
        ("Logística", "Rumbo Sur", ContactCategory.Provider),
        ("Estudio", "Piedra Luma", ContactCategory.Client),
        ("Tienda", "Dársena", ContactCategory.Both),
        ("Empaques", "Cedro Vivo", ContactCategory.Provider),
        ("Bodega", "Solar Verde", ContactCategory.Client),
        ("Oficina", "Costa Clara", ContactCategory.Both),
        ("Mantenimiento", "Cauce", ContactCategory.Provider),
        ("Comercial", "Valle Azul", ContactCategory.Client),
        ("Textiles", "Pórtico", ContactCategory.Both),
        ("Servicios", "Roble Claro", ContactCategory.Provider),
        ("Papelería", "Línea Nova", ContactCategory.Client)
    ];

    internal static string GetPath(string contentRoot)
    {
        var localRoot = Environment.GetEnvironmentVariable("HNC_DEMO_ROOT")
            ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!Path.IsPathFullyQualified(localRoot))
        {
            throw new InvalidOperationException("La raíz de la demo debe ser una ruta absoluta.");
        }

        var path = Path.GetFullPath(Path.Combine(localRoot, "HncContacts", "Demo", "hnc-demo.db"));
        var relative = Path.GetRelativePath(contentRoot, path);
        if (!Path.IsPathRooted(relative) && !relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("La base de demostración debe quedar fuera del directorio del proyecto.");
        }

        return path;
    }

    internal static async Task<int> SeedAsync(ApplicationDbContext db)
    {
        await db.Database.MigrateAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Contacts.AnyAsync())
        {
            return 0;
        }

        var now = DateTime.UtcNow;
        for (var i = 0; i < DirectoryEntries.Length; i++)
        {
            var entry = DirectoryEntries[i];
            var number = i + 1;
            var id = number.ToString("D2", CultureInfo.InvariantCulture);
            var phone = number is 1 or 2 ? "900010001" : "9000100" + id;
            var email = number switch
            {
                1 => "Recepcion@directorio-demo.test",
                2 => "recepcion@directorio-demo.test",
                _ => $"contacto-{id}@directorio-demo.test"
            };
            var contact = new Contact
            {
                Dni = "000000" + id,
                FirstNames = entry.FirstNames,
                LastNames = entry.LastNames,
                Category = entry.Category,
                Phones = [new ContactPhone
                {
                    Number = number == 2 ? "+51" + phone : phone,
                    NormalizedNumber = "+51" + phone
                }],
                Emails = [new ContactEmail { Address = email, NormalizedAddress = email.ToLowerInvariant() }],
                Photo = CreatePhoto(i, now)
            };
            if (i % 4 == 0)
            {
                var extraPhone = "9000200" + id;
                var extraEmail = $"alterno-{id}@directorio-demo.test";
                contact.Phones.Add(new ContactPhone { Number = extraPhone, NormalizedNumber = "+51" + extraPhone });
                contact.Emails.Add(new ContactEmail { Address = extraEmail, NormalizedAddress = extraEmail });
            }
            db.Contacts.Add(contact);
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return DirectoryEntries.Length;
    }

    private static ContactPhoto CreatePhoto(int index, DateTime now)
    {
        var accent = (index % 4) switch
        {
            0 => new SKColor(8, 95, 88),
            1 => new SKColor(50, 80, 117),
            2 => new SKColor(114, 74, 39),
            _ => new SKColor(96, 60, 93)
        };
        using var bitmap = new SKBitmap(128, 128);
        using var canvas = new SKCanvas(bitmap);
        using var paint = new SKPaint { Color = accent, IsAntialias = true };
        canvas.Clear(new SKColor(237, 243, 244));
        canvas.DrawRect(18, 82, 92, 27, paint);
        canvas.DrawCircle(48 + index % 5 * 8, 49, 21, paint);
        using var image = SKImage.FromBitmap(bitmap);
        var format = index % 2 == 0 ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg;
        using var encoded = image.Encode(format, 90);
        return new ContactPhoto
        {
            Content = encoded.ToArray(),
            ContentType = format == SKEncodedImageFormat.Png ? "image/png" : "image/jpeg",
            UpdatedAtUtc = now
        };
    }
}
