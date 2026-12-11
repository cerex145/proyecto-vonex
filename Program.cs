using HncContacts.Access;
using HncContacts.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var provisionUser = args.Length > 0 && args[0] == "provision-user";
if (provisionUser && args.Length != 2)
{
    Console.Error.WriteLine("Uso: dotnet run --project HncContacts.csproj -- provision-user <correo>");
    return 1;
}

var builder = WebApplication.CreateBuilder(provisionUser ? [] : args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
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
builder.Services.AddDataProtection().SetApplicationName("HncContacts");
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "__Host-HncContacts";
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
if (provisionUser)
{
    await using var scope = app.Services.CreateAsyncScope();
    return await UserProvisioning.RunAsync(scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>(), args[1]);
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
