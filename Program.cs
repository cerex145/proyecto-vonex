using HncContacts.Access;
using HncContacts.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var seedDemo = args.FirstOrDefault() == "seed-demo";
var demo = args.FirstOrDefault() == "demo";
var useDemo = seedDemo || demo;
var commandArgs = demo ? args[1..] : args;
var provisionUser = commandArgs.FirstOrDefault() == "provision-user";
if ((seedDemo && args.Length != 1) || (demo && commandArgs.Length > 0 && !provisionUser)
    || (provisionUser && commandArgs.Length != 2))
{
    Console.Error.WriteLine("Comandos: seed-demo, demo, demo provision-user <correo>, provision-user <correo>.");
    return 1;
}

var builder = useDemo
    ? WebApplication.CreateBuilder(new WebApplicationOptions { Args = [], EnvironmentName = Environments.Development })
    : WebApplication.CreateBuilder(provisionUser ? [] : args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (useDemo)
{
    string demoPath;
    try
    {
        demoPath = DemoDatabase.GetPath(builder.Environment.ContentRootPath);
    }
    catch (InvalidOperationException exception)
    {
        Console.Error.WriteLine(exception.Message);
        return 1;
    }
    if (seedDemo)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(demoPath)!);
    }
    else if (!File.Exists(demoPath))
    {
        Console.Error.WriteLine("Ejecuta seed-demo para crear la base de demostración.");
        return 1;
    }

    connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = demoPath,
        Mode = seedDemo ? SqliteOpenMode.ReadWriteCreate : SqliteOpenMode.ReadWrite
    }.ToString();
    if (!seedDemo && !provisionUser)
    {
        builder.WebHost.ConfigureKestrel(options =>
            options.ListenLocalhost(DemoDatabase.Port, endpoint => endpoint.UseHttps()));
    }
}

if (connectionString is null)
{
    throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
}
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = true;
        options.User.RequireUniqueEmail = true;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddDataProtection().SetApplicationName(useDemo ? "HncContacts-Demo" : "HncContacts");
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = useDemo ? "__Host-HncContacts-Demo" : "__Host-HncContacts";
    options.Cookie.Path = "/";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = false;
    options.Events.OnSigningIn = context =>
    {
        context.Properties.IsPersistent = true;
        return Task.CompletedTask;
    };
});
builder.Services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.Always);
builder.Services.AddRazorPages(options =>
{
    var conventions = options.Conventions;
    conventions.AuthorizeFolder("/");
    conventions.AllowAnonymousToPage("/Error");
    conventions.AuthorizeAreaFolder("Identity", "/");
    foreach (var page in new[] { "/Account/Register", "/Account/RegisterConfirmation", "/Account/ExternalLogin" })
    {
        conventions.AddAreaPageRouteModelConvention("Identity", page, model => model.Selectors.Clear());
    }
});

await using var app = builder.Build();
if (seedDemo)
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var inserted = await DemoDatabase.SeedAsync(db);
    Console.WriteLine(inserted == 0
        ? "La base demo ya tiene contactos. Se conservaron sus fichas."
        : $"Contactos sintéticos creados: {inserted}.");
    Console.WriteLine($"Base de demostración: {db.Database.GetDbConnection().DataSource}");
    return 0;
}
if (provisionUser)
{
    await using var scope = app.Services.CreateAsyncScope();
    return await UserProvisioning.RunAsync(scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>(), commandArgs[1]);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

await app.RunAsync();
return 0;
