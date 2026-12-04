using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Softpan.Domain.Entities;

namespace Softpan.Infrastructure.Data;

/// <summary>
/// Crea los roles de Identity y el usuario administrador inicial.
/// Es idempotente: se puede ejecutar en cada arranque sin duplicar datos.
/// </summary>
public static class DbInitializer
{
    // Roles que el código usa hoy. Al separar POS/Online se suman
    // AdminPos, AdminOnline y ClienteOnline.
    private static readonly string[] Roles = ["Admin", "Vendedor", "Cliente"];

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in Roles)
        {
            if (await roleManager.RoleExistsAsync(role))
                continue;

            var result = await roleManager.CreateAsync(new IdentityRole(role));
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"No se pudo crear el rol '{role}': {Describe(result)}");

            logger.LogInformation("Rol '{Role}' creado", role);
        }

        var email = configuration["Seed:AdminEmail"];
        var password = configuration["Seed:AdminPassword"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "Seed del administrador omitido: configurá Seed:AdminEmail y Seed:AdminPassword");
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                Email = email,
                UserName = email,
                FirstName = configuration["Seed:AdminFirstName"] ?? "Admin",
                LastName = configuration["Seed:AdminLastName"] ?? "Softpan",
                EmailConfirmed = true
            };

            var created = await userManager.CreateAsync(admin, password);
            if (!created.Succeeded)
                throw new InvalidOperationException(
                    $"No se pudo crear el administrador '{email}': {Describe(created)}");

            logger.LogInformation("Administrador '{Email}' creado", email);
        }

        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            var added = await userManager.AddToRoleAsync(admin, "Admin");
            if (!added.Succeeded)
                throw new InvalidOperationException(
                    $"No se pudo asignar el rol Admin a '{email}': {Describe(added)}");

            logger.LogInformation("Rol Admin asignado a '{Email}'", email);
        }
    }

    private static string Describe(IdentityResult result) =>
        string.Join(", ", result.Errors.Select(e => e.Description));
}
