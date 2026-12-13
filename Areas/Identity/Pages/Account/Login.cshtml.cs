using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HncContacts.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class LoginModel(SignInManager<IdentityUser> signInManager) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    [BindProperty]
    public Credentials Input { get; set; } = new();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await signInManager.PasswordSignInAsync(
            Input.Email.Trim(), Input.Password, isPersistent: true, lockoutOnFailure: true);
        var destination = Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : Url.Content("~/Contacts");

        if (result.Succeeded)
        {
            return LocalRedirect(destination);
        }

        if (result.RequiresTwoFactor)
        {
            return RedirectToPage("./LoginWith2fa", new
            {
                ReturnUrl = destination,
                RememberMe = true
            });
        }

        ModelState.AddModelError(string.Empty, "No se pudo iniciar sesión con esas credenciales.");
        return Page();
    }

    public class Credentials
    {
        [Required(ErrorMessage = "Introduce el correo.")]
        [EmailAddress(ErrorMessage = "Introduce un correo válido.")]
        [StringLength(254)]
        [Display(Name = "Correo")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Introduce la contraseña.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Password { get; set; } = string.Empty;
    }
}
