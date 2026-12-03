using Microsoft.AspNetCore.Identity;
using Campus.Web.Models;

namespace Campus.Web.Data;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var role in new[] { "Admin", "Student" })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                if (!result.Succeeded) throw new InvalidOperationException($"Could not create the {role} role.");
            }
        }

        // Bootstrap an administrator only when both values are explicitly supplied through user-secrets or environment config.
        var email = configuration["SeedAdmin:Email"]?.Trim();
        var password = configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser { UserName = email, Email = email, FirstName = "System", LastName = "Admin" };
            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded) throw new InvalidOperationException("Could not bootstrap the configured administrator. Check password policy and logs.");
        }
        else if (!await userManager.CheckPasswordAsync(admin, password))
        {
            throw new InvalidOperationException("The configured SeedAdmin email already belongs to an account with a different password; refusing to promote it.");
        }
        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            var result = await userManager.AddToRoleAsync(admin, "Admin");
            if (!result.Succeeded) throw new InvalidOperationException("Could not assign the Admin role to the configured account.");
        }
        if (await userManager.IsInRoleAsync(admin, "Student"))
        {
            var result = await userManager.RemoveFromRoleAsync(admin, "Student");
            if (!result.Succeeded) throw new InvalidOperationException("Could not remove the Student role from the configured administrator.");
        }
    }
}
