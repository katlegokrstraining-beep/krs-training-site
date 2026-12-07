using KRS.Api.Authorization;
using Microsoft.AspNetCore.Identity;

namespace KRS.Api.Data;

public static class DbInitializer
{
    private const string AdministratorRole = KrsRoles.SystemAdministrator;

    public static async Task InitializeAsync(
        IServiceProvider services,
        IConfiguration configuration,
        ILogger logger)
    {
        using var scope = services.CreateScope();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<IdentityUser>>();

        await SeedRolesAsync(roleManager);
        await SeedAdministratorsAsync(userManager, configuration, logger);
    }

    private static async Task SeedRolesAsync(
        RoleManager<IdentityRole> roleManager)
    {
        foreach (var roleName in KrsRoles.All)
        {
            if (await roleManager.RoleExistsAsync(roleName))
                continue;

            var result = await roleManager.CreateAsync(new IdentityRole(roleName));

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not create KRS role '{roleName}': " +
                    string.Join("; ", result.Errors.Select(error => error.Description)));
            }
        }
    }

    private static async Task SeedAdministratorsAsync(
        UserManager<IdentityUser> userManager,
        IConfiguration configuration,
        ILogger logger)
    {
        var administrators = configuration
            .GetSection("BootstrapAdmins")
            .GetChildren();

        foreach (var administrator in administrators)
        {
            var email = administrator["Email"]?.Trim();
            var password = administrator["Password"];

            if (string.IsNullOrWhiteSpace(email))
                continue;

            var user = await userManager.FindByEmailAsync(email);

            if (user is null)
            {
                if (string.IsNullOrWhiteSpace(password))
                {
                    logger.LogWarning(
                        "Administrator account {Email} was not created because its BootstrapAdmins password is not configured.",
                        email);
                    continue;
                }

                user = new IdentityUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync(user, password);

                if (!createResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create KRS administrator '{email}': " +
                        string.Join("; ", createResult.Errors.Select(error => error.Description)));
                }

                logger.LogInformation(
                    "Created KRS administrator account for {Email}.", email);
            }

            if (!await userManager.IsInRoleAsync(user, AdministratorRole))
            {
                var roleResult = await userManager.AddToRoleAsync(
                    user, AdministratorRole);

                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not assign the System Administrator role to '{email}': " +
                        string.Join("; ", roleResult.Errors.Select(error => error.Description)));
                }

                logger.LogInformation(
                    "Assigned the System Administrator role to {Email}.", email);
            }
        }
    }
}
