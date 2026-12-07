using KRS.Api.Authorization;
using Microsoft.AspNetCore.Identity;

namespace KRS.Api.Data;

public static class KrsIdentitySeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration,
        ILogger logger)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        foreach (var roleName in KrsRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(roleName));
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create KRS role '{roleName}': " +
                        string.Join("; ", result.Errors.Select(x => x.Description)));
                }
            }
        }

        var email = configuration["BootstrapAdmin:Email"];
        var password = configuration["BootstrapAdmin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "Bootstrap administrator was not configured. KRS roles were seeded, but no administrator account was created.");
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(admin, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Could not create the bootstrap administrator: " +
                    string.Join("; ", createResult.Errors.Select(x => x.Description)));
            }

            logger.LogInformation("Created the configured KRS bootstrap administrator.");
        }

        if (!await userManager.IsInRoleAsync(admin, KrsRoles.SystemAdministrator))
        {
            var roleResult = await userManager.AddToRoleAsync(
                admin, KrsRoles.SystemAdministrator);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Could not assign the System Administrator role: " +
                    string.Join("; ", roleResult.Errors.Select(x => x.Description)));
            }
        }
    }
}
