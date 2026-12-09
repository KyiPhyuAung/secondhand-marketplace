using Microsoft.AspNetCore.Identity;
using Marketplace.Web.Models;

namespace Marketplace.Web.Data;

public static class IdentitySeeder
{
    private static readonly string[] Roles =
    {
        "SuperAdmin",
        "Admin",
        "Moderator",
        "Seller",
        "User"
    };

    public static async Task SeedAsync(
        IServiceProvider serviceProvider,
        IConfiguration configuration)
    {
        var roleManager =
            serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        var userManager =
            serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // Create roles if they do not already exist.
        foreach (var roleName in Roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var roleResult =
                    await roleManager.CreateAsync(
                        new IdentityRole(roleName));

                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create role '{roleName}'.");
                }
            }
        }

        // Read the initial SuperAdmin credentials from configuration/User Secrets.
        var adminEmail =
            configuration["SeedAdmin:Email"];

        var adminPassword =
            configuration["SeedAdmin:Password"];

        if (string.IsNullOrWhiteSpace(adminEmail) ||
            string.IsNullOrWhiteSpace(adminPassword))
        {
            // Roles can still be seeded even when no development
            // SuperAdmin credentials have been configured.
            return;
        }

        var admin =
            await userManager.FindByEmailAsync(adminEmail);

        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                DisplayName = "Marketplace Owner",
                CreatedAt = DateTime.UtcNow
            };

            var createResult =
                await userManager.CreateAsync(
                    admin,
                    adminPassword);

            if (!createResult.Succeeded)
            {
                var errors = string.Join(
                    ", ",
                    createResult.Errors.Select(x => x.Description));

                throw new InvalidOperationException(
                    $"Could not create SuperAdmin: {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(
                admin,
                "SuperAdmin"))
        {
            var roleResult =
                await userManager.AddToRoleAsync(
                    admin,
                    "SuperAdmin");

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Could not assign the SuperAdmin role.");
            }
        }
    }
}