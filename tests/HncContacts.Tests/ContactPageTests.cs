using System.Security.Claims;
using HncContacts.Data;
using HncContacts.Models;
using HncContacts.Pages.Contacts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;
using Xunit;

namespace HncContacts.Tests;

public sealed class ContactPageTests : IAsyncLifetime
{
    private const string ActorId = "operator-synthetic";
    private readonly SqliteConnection connection = new("Data Source=:memory:;Foreign Keys=True");

    public async Task InitializeAsync()
    {
        await connection.OpenAsync();
        await using var db = OpenContext();
        await db.Database.MigrateAsync();
        db.Users.Add(new IdentityUser { Id = ActorId });
        await db.SaveChangesAsync();
    }

    public Task DisposeAsync() => connection.DisposeAsync().AsTask();

    [Fact]
    public async Task CreateAndReadKeepAllMediaAndLeadingZero()
    {
        await using var db = OpenContext();
        var create = WithRequest(new CreateModel(db));
        create.OnGet();
        Assert.Equal([string.Empty], create.Input.Phones);
        Assert.Equal([string.Empty], create.Input.Emails);

        var id = await CreateAsync(ValidInput());
        var details = WithRequest(new DetailsModel(db));
        Assert.IsType<PageResult>(await details.OnGetAsync(id));
        var contact = Assert.IsType<ContactView>(details.Contact);
        Assert.Equal("01234567", contact.Dni);
        Assert.Equal(["900000001", "+51900000002"], contact.Phones);
        Assert.Equal(["Uno@example.test", "dos@example.test"], contact.Emails);
        Assert.Equal(["+51900000001", "+51900000002"], await db.ContactPhones
            .OrderBy(phone => phone.Id).Select(phone => phone.NormalizedNumber).ToListAsync());
        Assert.Equal(["uno@example.test", "dos@example.test"], await db.ContactEmails
            .OrderBy(email => email.Id).Select(email => email.NormalizedAddress).ToListAsync());
    }

    [Fact]
    public async Task ListCombinesSearchAndCategoryAndReturnsAllMedia()
    {
        var both = await CreateAsync(ValidInput());
        await CreateAsync(ValidInput("01234568", ContactCategory.Client));
        await CreateAsync(ValidInput("01234569", ContactCategory.Provider));
        await using var db = OpenContext();

        foreach (var term in new[] { "Ana", "Prueba", "ana prueba", "01234567", "+51900000001", "900000002", "DOS@EXAMPLE.TEST" })
        {
            var index = WithRequest(new IndexModel(db) { Q = term, Category = ContactCategory.Both });
            await index.OnGetAsync();
            var row = Assert.Single(index.Contacts);
            Assert.Equal(both, row.Id);
            Assert.Equal(2, row.Phones.Count);
            Assert.Equal(2, row.Emails.Count);
            Assert.True(index.HasFilters);
        }

        foreach (var category in new[] { ContactCategory.Client, ContactCategory.Provider, ContactCategory.Both })
        {
            var index = WithRequest(new IndexModel(db) { Category = category });
            await index.OnGetAsync();
            Assert.Equal(category == ContactCategory.Both ? 1 : 2, index.Contacts.Count);
            Assert.Contains(index.Contacts, contact => contact.Id == both);
        }

        var noMatch = WithRequest(new IndexModel(db) { Q = "01234568", Category = ContactCategory.Provider });
        await noMatch.OnGetAsync();
        Assert.Empty(noMatch.Contacts);
        Assert.Equal(0, noMatch.TotalContacts);
        Assert.Equal(1, noMatch.TotalPages);
        Assert.Equal(1, noMatch.CurrentPage);
        var unfiltered = WithRequest(new IndexModel(db));
        await unfiltered.OnGetAsync();
        Assert.Equal(3, unfiltered.Contacts.Count);
        Assert.False(unfiltered.HasFilters);
    }

    [Fact]
    public async Task ListPaginatesFilteredResultsInStableOrderAndClampsPage()
    {
        await using var db = OpenContext();
        var matches = Enumerable.Range(1, 25).Select(index => new Contact
        {
            Dni = $"1000{index:D4}",
            FirstNames = "Contacto de prueba",
            LastNames = index is >= 19 and <= 21
                ? "Paginacion 19"
                : $"Paginacion {index:D2}",
            Category = ContactCategory.Client,
            Phones = [new ContactPhone { Number = "900000001", NormalizedNumber = "+51900000001" }],
            Emails = [new ContactEmail
            {
                Address = $"contacto-{index}@example.test",
                NormalizedAddress = $"contacto-{index}@example.test"
            }]
        }).ToList();
        db.Contacts.AddRange(matches);
        db.Contacts.AddRange(Enumerable.Range(1, 3).Select(index => new Contact
        {
            Dni = $"2000{index:D4}",
            FirstNames = "Proveedor",
            LastNames = $"Ajeno {index:D2}",
            Category = ContactCategory.Provider
        }));
        await db.SaveChangesAsync();

        var secondPage = WithRequest(new IndexModel(db)
        {
            Q = "Contacto de prueba",
            Category = ContactCategory.Client
        });
        await secondPage.OnGetAsync(2);

        Assert.Equal(25, secondPage.TotalContacts);
        Assert.Equal(2, secondPage.TotalPages);
        Assert.Equal(2, secondPage.CurrentPage);
        Assert.Equal(21, secondPage.FirstResult);
        Assert.Equal(25, secondPage.LastResult);
        Assert.Equal(matches.Skip(IndexModel.PageSize).Select(contact => contact.Id),
            secondPage.Contacts.Select(contact => contact.Id));
        Assert.All(secondPage.Contacts, contact => Assert.Equal(ContactCategory.Client, contact.Category));

        var outOfRange = WithRequest(new IndexModel(db)
        {
            Q = "Contacto de prueba",
            Category = ContactCategory.Client
        });
        await outOfRange.OnGetAsync(int.MaxValue);
        Assert.Equal(2, outOfRange.CurrentPage);
        Assert.Equal(5, outOfRange.Contacts.Count);

        var firstPage = WithRequest(new IndexModel(db)
        {
            Q = "Contacto de prueba",
            Category = ContactCategory.Client
        });
        await firstPage.OnGetAsync(0);
        Assert.Equal(1, firstPage.CurrentPage);
        Assert.Equal(IndexModel.PageSize, firstPage.Contacts.Count);
    }

    [Fact]
    public async Task NameSearchMatchesAccentedLettersAndTreatsWildcardsAsText()
    {
        var input = ValidInput();
        input.FirstNames = "Érica";
        var id = await CreateAsync(input);
        await using var db = OpenContext();

        var name = WithRequest(new IndexModel(db) { Q = "ÉRICA prueba" });
        await name.OnGetAsync();
        Assert.Equal(id, Assert.Single(name.Contacts).Id);

        var wildcard = WithRequest(new IndexModel(db) { Q = "Éri%a" });
        await wildcard.OnGetAsync();
        Assert.Empty(wildcard.Contacts);
    }

    [Theory]
    [InlineData("0145")]
    [InlineData("+56900000001")]
    [InlineData("800000001")]
    [InlineData("٩00000001")]
    [InlineData("")]
    public async Task InvalidPhonePreservesPostedRowsAndWritesNothing(string invalid)
    {
        await using var db = OpenContext();
        var input = ValidInput();
        input.Phones = ["900000001", invalid, null];
        var create = WithRequest(new CreateModel(db) { Input = input });

        Assert.IsType<PageResult>(await create.OnPostAsync());
        Assert.Contains("Input.Phones[1]", create.ModelState.Keys);
        Assert.Contains("Input.Phones[2]", create.ModelState.Keys);
        Assert.Equal(new string?[] { "900000001", invalid, null }, create.Input.Phones);
        Assert.False(await db.Contacts.AnyAsync());
    }

    [Fact]
    public async Task InvalidContactReportsIdentityAndCollectionErrors()
    {
        await using var db = OpenContext();
        var input = new ContactInput { Dni = "0123456７", Category = (ContactCategory)4 };
        var create = WithRequest(new CreateModel(db) { Input = input });

        Assert.IsType<PageResult>(await create.OnPostAsync());
        foreach (var field in new[] { "FirstNames", "LastNames", "Dni", "Category", "Phones", "Emails" })
        {
            Assert.Contains($"Input.{field}", create.ModelState.Keys);
        }
        Assert.False(await db.Contacts.AnyAsync());
    }

    [Fact]
    public async Task DuplicateMediaWithinOneContactAreRejectedAndSharingAcrossContactsWorks()
    {
        await CreateAsync(ValidInput());
        await CreateAsync(ValidInput("01234568"));
        await using var db = OpenContext();
        var input = ValidInput("01234569");
        input.Phones.Add("+51900000001");
        input.Emails.Add(" uno@EXAMPLE.test ");
        input.Emails.Add("nombre correo@example.test");
        var create = WithRequest(new CreateModel(db) { Input = input });

        Assert.IsType<PageResult>(await create.OnPostAsync());
        Assert.Contains("Input.Phones[2]", create.ModelState.Keys);
        Assert.Contains("Input.Emails[2]", create.ModelState.Keys);
        Assert.Contains("Input.Emails[3]", create.ModelState.Keys);
        Assert.Equal(2, await db.Contacts.CountAsync());
    }

    [Fact]
    public async Task EditPreloadsAndAppliesChangesToBothCollections()
    {
        var id = await CreateAsync(ValidInput());
        await using var db = OpenContext();
        var edit = WithRequest(new EditModel(db));
        Assert.IsType<PageResult>(await edit.OnGetAsync(id));
        Assert.Equal(id, edit.ContactId);
        Assert.Equal(2, edit.Input.Phones.Count);
        Assert.Equal(2, edit.Input.Emails.Count);

        edit.Input.LastNames = "Actualizado";
        edit.Input.Phones = ["+51900000001", "900000003"];
        edit.Input.Emails = ["uno@example.test", "tres@example.test"];
        Assert.Equal("./Details", Assert.IsType<RedirectToPageResult>(await edit.OnPostAsync(id)).PageName);

        await using var readDb = OpenContext();
        var details = WithRequest(new DetailsModel(readDb));
        await details.OnGetAsync(id);
        var contact = Assert.IsType<ContactView>(details.Contact);
        Assert.Equal("Actualizado", contact.LastNames);
        Assert.Equal(["+51900000001", "900000003"], contact.Phones);
        Assert.Equal(["uno@example.test", "tres@example.test"], contact.Emails);
    }

    [Fact]
    public async Task SqliteDniConflictReturnsFieldErrorAndRollsBackChanges()
    {
        var id = await CreateAsync(ValidInput());
        await using var createDb = OpenContext();
        var create = WithRequest(new CreateModel(createDb) { Input = ValidInput() });
        Assert.IsType<PageResult>(await create.OnPostAsync());
        Assert.Contains("Input.Dni", create.ModelState.Keys);

        await CreateAsync(ValidInput("01234568"));
        await using var editDb = OpenContext();
        var changes = ValidInput("01234568");
        changes.FirstNames = "Reemplazo";
        changes.Phones = ["900000003"];
        changes.Emails = ["nuevo@example.test"];
        var edit = WithRequest(new EditModel(editDb) { Input = changes });
        Assert.IsType<PageResult>(await edit.OnPostAsync(id));
        Assert.Contains("Input.Dni", edit.ModelState.Keys);
        Assert.Equal(["900000003"], edit.Input.Phones);

        await using var readDb = OpenContext();
        var details = WithRequest(new DetailsModel(readDb));
        await details.OnGetAsync(id);
        var contact = Assert.IsType<ContactView>(details.Contact);
        Assert.Equal("01234567", contact.Dni);
        Assert.Equal("Ana", contact.FirstNames);
        Assert.Equal(["900000001", "+51900000002"], contact.Phones);
        Assert.Equal(["Uno@example.test", "dos@example.test"], contact.Emails);
    }

    [Fact]
    public async Task DeleteGetOnlyConfirmsAndPostRemovesContactAndMedia()
    {
        var id = await CreateAsync(ValidInput());
        await using var db = OpenContext();
        var delete = WithRequest(new DeleteModel(db));
        Assert.IsType<PageResult>(await delete.OnGetAsync(id));
        Assert.Equal(id, delete.Contact?.Id);
        Assert.True(await db.Contacts.AnyAsync());

        Assert.Equal("./Index", Assert.IsType<RedirectToPageResult>(await delete.OnPostAsync(id)).PageName);
        Assert.Equal("Contacto eliminado.", delete.StatusMessage);
        Assert.False(await db.Contacts.AnyAsync());
        Assert.False(await db.ContactPhones.AnyAsync());
        Assert.False(await db.ContactEmails.AnyAsync());
        Assert.False(await db.ContactPhotos.AnyAsync());
        Assert.IsType<NotFoundResult>(await WithRequest(new PhotoModel(db)).OnGetAsync(id));
        Assert.IsType<NotFoundResult>(await delete.OnPostAsync(id));
        Assert.IsType<NotFoundResult>(await WithRequest(new DetailsModel(db)).OnGetAsync(id));
        Assert.IsType<NotFoundResult>(await WithRequest(new EditModel(db)).OnGetAsync(id));
    }

    [Fact]
    public async Task CreateRequiresPhotoAndRejectsFakeTruncatedOrOversizedData()
    {
        await using var db = OpenContext();
        var jpeg = Encode(SKEncodedImageFormat.Jpeg);
        var png = Encode(SKEncodedImageFormat.Png);
        IFormFile?[] badFiles =
        [
            null,
            Upload([1, 2, 3]),
            Upload(jpeg[..^2]),
            Upload(png[..^12]),
            Upload(Encode(SKEncodedImageFormat.Webp)),
            Upload(new byte[5 * 1024 * 1024 + 1]),
            Upload(Encode(SKEncodedImageFormat.Png, width: 2049))
        ];
        foreach (var file in badFiles)
        {
            var input = ValidInput();
            input.Photo = file;
            var create = WithRequest(new CreateModel(db) { Input = input });
            Assert.IsType<PageResult>(await create.OnPostAsync());
            Assert.Contains("Input.Photo", create.ModelState.Keys);
        }
        Assert.False(await db.Contacts.AnyAsync());
        Assert.False(await db.ContactPhotos.AnyAsync());
    }

    [Theory]
    [InlineData(SKEncodedImageFormat.Jpeg, "image/jpeg")]
    [InlineData(SKEncodedImageFormat.Png, "image/png")]
    public async Task ReadPhotoUsesDecodedFormatInsteadOfSuppliedMetadata(SKEncodedImageFormat format, string expectedType)
    {
        var input = ValidInput();
        input.Photo = Upload(Encode(format, width: 2048));
        var id = await CreateAsync(input);
        await using var db = OpenContext();

        var details = WithRequest(new DetailsModel(db));
        Assert.IsType<PageResult>(await details.OnGetAsync(id));
        Assert.True(details.HasPhoto);

        var page = WithRequest(new PhotoModel(db));
        var result = Assert.IsType<FileContentResult>(await page.OnGetAsync(id));
        Assert.Equal(expectedType, result.ContentType);
        Assert.Equal("nosniff", page.Response.Headers.XContentTypeOptions.ToString());
        using var decoded = SKBitmap.Decode(result.FileContents);
        Assert.NotNull(decoded);
        Assert.Equal(2048, decoded.Width);
    }

    [Fact]
    public async Task EditKeepsPhotoWithoutUploadOrOnFailureAndSavesValidReplacement()
    {
        var id = await CreateAsync(ValidInput());
        await using var db = OpenContext();
        var before = await db.ContactPhotos.AsNoTracking().SingleAsync();

        var noUpload = WithRequest(new EditModel(db));
        Assert.IsType<PageResult>(await noUpload.OnGetAsync(id));
        Assert.True(noUpload.HasPhoto);
        Assert.Null(noUpload.Input.Photo);
        Assert.IsType<RedirectToPageResult>(await noUpload.OnPostAsync(id));
        Assert.Equal(before.Content, (await db.ContactPhotos.AsNoTracking().SingleAsync()).Content);

        var invalid = WithRequest(new EditModel(db)
        {
            Input = ValidInput()
        });
        invalid.Input.FirstNames = "No persistido";
        invalid.Input.Photo = Upload([0]);
        Assert.IsType<PageResult>(await invalid.OnPostAsync(id));
        Assert.True(invalid.HasPhoto);
        Assert.Contains("Input.Photo", invalid.ModelState.Keys);
        Assert.Equal("Ana", await db.Contacts.Select(contact => contact.FirstNames).SingleAsync());
        Assert.Equal(before.Content, (await db.ContactPhotos.AsNoTracking().SingleAsync()).Content);

        var valid = WithRequest(new EditModel(db) { Input = ValidInput() });
        valid.Input.Photo = Upload(Encode(SKEncodedImageFormat.Jpeg));
        Assert.IsType<RedirectToPageResult>(await valid.OnPostAsync(id));
        var after = await db.ContactPhotos.AsNoTracking().SingleAsync();
        Assert.Equal("image/jpeg", after.ContentType);
        Assert.False(before.Content.SequenceEqual(after.Content));
        Assert.Equal(id, after.ContactId);
    }

    [Fact]
    public async Task SharedMediaUseNormalizedValuesAndExcludeOwnContact()
    {
        var original = ValidInput();
        var id = await CreateAsync(original);
        await using var db = OpenContext();
        var details = WithRequest(new DetailsModel(db));
        await details.OnGetAsync(id);
        Assert.False(details.HasSharedMedia);

        var phoneMatch = ValidInput("01234568");
        phoneMatch.Phones = ["+51900000001"];
        phoneMatch.Emails = ["distinto@example.test"];
        var phoneMatchId = await CreateAsync(phoneMatch);
        await details.OnGetAsync(id);
        Assert.True(details.HasSharedMedia);

        var emailMatch = ValidInput("01234569");
        emailMatch.Phones = ["900000005"];
        emailMatch.Emails = ["UNO@EXAMPLE.TEST"];
        var emailMatchId = await CreateAsync(emailMatch);
        await details.OnGetAsync(emailMatchId);
        Assert.True(details.HasSharedMedia);
        await details.OnGetAsync(phoneMatchId);
        Assert.True(details.HasSharedMedia);
    }

    [Fact]
    public async Task AuditContainsSuccessfulMutationsAndSurvivesDeletion()
    {
        var id = await CreateAsync(ValidInput());
        await using (var invalidDb = OpenContext())
        {
            var invalid = WithRequest(new CreateModel(invalidDb) { Input = ValidInput() });
            Assert.IsType<PageResult>(await invalid.OnPostAsync());
        }
        await using var db = OpenContext();
        Assert.Single(await db.AuditEvents.AsNoTracking().ToListAsync());

        var edit = WithRequest(new EditModel(db) { Input = ValidInput() });
        Assert.IsType<RedirectToPageResult>(await edit.OnPostAsync(id));
        var delete = WithRequest(new DeleteModel(db));
        Assert.IsType<PageResult>(await delete.OnGetAsync(id));
        Assert.Equal(2, await db.AuditEvents.CountAsync());
        Assert.IsType<RedirectToPageResult>(await delete.OnPostAsync(id));

        Assert.False(await db.Contacts.AnyAsync());
        var audit = WithRequest(new HncContacts.Pages.Audit.IndexModel(db));
        await audit.OnGetAsync();
        Assert.Equal(["Delete", "Edit", "Create"], audit.Events.Select(entry => entry.Action));
        Assert.All(audit.Events, entry =>
        {
            Assert.Equal(id, entry.ContactIdReference);
            Assert.Equal(ActorId, entry.ActorUserId);
            Assert.NotEqual(default, entry.OccurredAtUtc);
        });
    }

    [Fact]
    public async Task AuditFailureRollsBackCreateEditAndDelete()
    {
        var id = await CreateAsync(ValidInput());
        const string missingActor = "unknown-operator";
        await using (var db = OpenContext())
        {
            var create = WithRequest(new CreateModel(db) { Input = ValidInput("01234568") }, missingActor);
            await Assert.ThrowsAsync<DbUpdateException>(() => create.OnPostAsync());
        }
        await using (var db = OpenContext())
        {
            var input = ValidInput();
            input.LastNames = "Reemplazo";
            input.Phones = ["900000005"];
            var edit = WithRequest(new EditModel(db) { Input = input }, missingActor);
            await Assert.ThrowsAsync<DbUpdateException>(() => edit.OnPostAsync(id));
        }
        await using (var db = OpenContext())
        {
            var delete = WithRequest(new DeleteModel(db), missingActor);
            await Assert.ThrowsAsync<DbUpdateException>(() => delete.OnPostAsync(id));
        }

        await using var readDb = OpenContext();
        var details = WithRequest(new DetailsModel(readDb));
        await details.OnGetAsync(id);
        Assert.Equal("Prueba", details.Contact?.LastNames);
        Assert.Equal(["900000001", "+51900000002"], details.Contact?.Phones);
        Assert.True(details.HasPhoto);
        Assert.Equal(1, await readDb.Contacts.CountAsync());
        Assert.Equal(2, await readDb.ContactPhones.CountAsync());
        Assert.Equal(2, await readDb.ContactEmails.CountAsync());
        Assert.Equal(1, await readDb.ContactPhotos.CountAsync());
        Assert.Equal(1, await readDb.AuditEvents.CountAsync());
    }

    [Fact]
    public async Task AuditPagesLimitResultsAndBreakTimestampTiesById()
    {
        await using var db = OpenContext();
        var oldest = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        for (var id = 1; id <= 51; id++)
        {
            db.AuditEvents.Add(new AuditEvent
            {
                Id = id,
                ActorUserId = ActorId,
                ContactIdReference = id,
                Action = "Create",
                OccurredAtUtc = id == 51 ? oldest : oldest.AddDays(1)
            });
        }
        await db.SaveChangesAsync();

        var audit = WithRequest(new HncContacts.Pages.Audit.IndexModel(db));
        await audit.OnGetAsync();
        Assert.Equal(1, audit.CurrentPage);
        Assert.Equal(2, audit.TotalPages);
        Assert.Equal(Enumerable.Range(1, 50).Reverse(), audit.Events.Select(entry => entry.ContactIdReference));
        await audit.OnGetAsync(2);
        Assert.Equal(2, audit.CurrentPage);
        Assert.Equal(51, Assert.Single(audit.Events).ContactIdReference);
        await audit.OnGetAsync(int.MaxValue);
        Assert.Equal(2, audit.CurrentPage);
    }

    private ApplicationDbContext OpenContext() => new(
        new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options);

    private async Task<int> CreateAsync(ContactInput input)
    {
        await using var db = OpenContext();
        var create = WithRequest(new CreateModel(db) { Input = input });
        var redirect = Assert.IsType<RedirectToPageResult>(await create.OnPostAsync());
        Assert.Equal("./Details", redirect.PageName);
        return Assert.IsType<int>(redirect.RouteValues!["id"]);
    }

    private static ContactInput ValidInput(string dni = "01234567", ContactCategory category = ContactCategory.Both) => new()
    {
        FirstNames = "Ana",
        LastNames = "Prueba",
        Dni = dni,
        Category = category,
        Phones = ["900000001", "+51900000002"],
        Emails = [" Uno@example.test ", "dos@example.test"],
        Photo = Upload(Encode(SKEncodedImageFormat.Png))
    };

    private static byte[] Encode(SKEncodedImageFormat format, int width = 8)
    {
        using var bitmap = new SKBitmap(width, 8);
        bitmap.Erase(SKColors.Teal);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 90);
        return data.ToArray();
    }

    private static IFormFile Upload(byte[] bytes) => new FormFile(
        new MemoryStream(bytes), 0, bytes.Length, "Input.Photo", "sintetica.txt")
    {
        Headers = new HeaderDictionary(),
        ContentType = "text/plain"
    };

    private static T WithRequest<T>(T page, string actor = ActorId) where T : PageModel
    {
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, actor)], "Prueba"))
        };
        page.PageContext = new PageContext { HttpContext = context };
        return page;
    }
}
