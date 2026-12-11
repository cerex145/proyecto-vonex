using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.AspNetCore.Identity;

namespace HncContacts.Access;

internal static class UserProvisioning
{
    public static async Task<int> RunAsync(UserManager<IdentityUser> users, string email)
    {
        email = email.Trim();
        if (email.Length > 254 || !new EmailAddressAttribute().IsValid(email))
        {
            Console.Error.WriteLine("Introduce un correo válido.");
            return 1;
        }

        var password = ReadPassword("Contraseña: ");
        if (string.IsNullOrEmpty(password) || password != ReadPassword("Confirma la contraseña: "))
        {
            Console.Error.WriteLine("Las contraseñas deben coincidir y tener contenido.");
            return 1;
        }

        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                Console.Error.WriteLine(error.Description);
            }

            return 1;
        }

        Console.WriteLine("Usuario aprovisionado.");
        return 0;
    }

    private static string? ReadPassword(string prompt)
    {
        Console.Write(prompt);
        if (Console.IsInputRedirected)
        {
            var password = Console.ReadLine();
            Console.WriteLine();
            return password;
        }

        var input = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return input.ToString();
            }

            if (key.Key == ConsoleKey.Backspace && input.Length > 0)
            {
                input.Length--;
            }
            else if (!char.IsControl(key.KeyChar))
            {
                input.Append(key.KeyChar);
            }
        }
    }
}
