namespace AdoptAPet.Web.Infrastructure.Seeding
{
    using Microsoft.AspNetCore.Identity;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    
    using GCommon;
    using Data.Models;

    public static class IdentityAdminSeeder
    {
        public static async Task SeedAdminAsync(IServiceProvider serviceProvider, IConfiguration configuration)
        {
            string? email = configuration["AdminSeed:Email"];
            string? password = configuration["AdminSeed:Password"];

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException("Administrator seed credentials are not configured.");
            }

            using IServiceScope scope = serviceProvider.CreateScope();

            UserManager<ApplicationUser> userManager = scope.ServiceProvider
                    .GetRequiredService<UserManager<ApplicationUser>>();

            ApplicationUser? adminUser = await userManager.FindByEmailAsync(email);

            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                };

                IdentityResult createResult = await userManager.CreateAsync(adminUser, password);

                if (!createResult.Succeeded)
                {
                    string errors = string.Join("; ", createResult.Errors.Select(error => error.Description));

                    throw new InvalidOperationException($"Failed to create administrator account: {errors}");
                }
            }

            if (!await userManager.IsInRoleAsync(adminUser, ApplicationRoles.Administrator))
            {
                IdentityResult roleResult = await userManager.AddToRoleAsync(adminUser, ApplicationRoles.Administrator);

                if (!roleResult.Succeeded)
                {
                    string errors = string.Join("; ", roleResult.Errors.Select(error => error.Description));

                    throw new InvalidOperationException($"Failed to assign Administrator role: {errors}");
                }
            }
        }
    }
}