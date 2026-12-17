namespace AdoptAPet.Web.Infrastructure.Seeding
{
    using Microsoft.AspNetCore.Identity;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;

    using Data.Models;

    using GCommon;

    public static class DemoAccountSeeder
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider, IConfiguration configuration)
        {
            string? ownerPassword = configuration["DemoSeed:OwnerPassword"];

            string? adminPassword = configuration["DemoSeed:AdminPassword"];

            // Demo login setup is optional.
            if (string.IsNullOrWhiteSpace(ownerPassword) || string.IsNullOrWhiteSpace(adminPassword))
            {
                return;
            }

            using IServiceScope scope = serviceProvider.CreateScope();

            UserManager<ApplicationUser> userManager = scope.ServiceProvider
                    .GetRequiredService<UserManager<ApplicationUser>>();

            string[] ownerEmails =
            {
                "demo.owner1@adoptapet.example",
                "demo.owner2@adoptapet.example",
                "demo.owner3@adoptapet.example"
            };

            foreach (string email in ownerEmails)
            {
                ApplicationUser? owner = await userManager.FindByEmailAsync(email);

                if (owner == null)
                {
                    owner = new ApplicationUser
                    {
                        UserName = email,
                        Email = email,
                        EmailConfirmed = true
                    };

                    IdentityResult createResult = await userManager.CreateAsync(owner);

                    EnsureSuccess(createResult, email);
                }

                if (!await userManager.HasPasswordAsync(owner))
                {
                    IdentityResult passwordResult = await userManager.AddPasswordAsync(owner, ownerPassword);

                    EnsureSuccess(passwordResult, email);
                }
            }

            const string demoAdminEmail = "demo.admin@adoptapet.example";

            ApplicationUser? demoAdmin = await userManager.FindByEmailAsync(demoAdminEmail);

            if (demoAdmin == null)
            {
                demoAdmin = new ApplicationUser
                {
                    UserName = demoAdminEmail,
                    Email = demoAdminEmail,
                    EmailConfirmed = true
                };

                IdentityResult createAdminResult = await userManager.CreateAsync(demoAdmin, adminPassword);

                EnsureSuccess(createAdminResult, demoAdminEmail);
            }
            else if (!await userManager.HasPasswordAsync(demoAdmin))
            {
                IdentityResult passwordResult = await userManager.AddPasswordAsync(demoAdmin, adminPassword);

                EnsureSuccess(passwordResult, demoAdminEmail);
            }

            if (!await userManager.IsInRoleAsync(demoAdmin, ApplicationRoles.Administrator))
            {
                IdentityResult roleResult = await userManager.AddToRoleAsync(demoAdmin, ApplicationRoles.Administrator);

                EnsureSuccess(roleResult, demoAdminEmail);
            }
        }
        private static void EnsureSuccess(IdentityResult result, string account)
        {
            if (result.Succeeded)
            {
                return;
            }

            string errors = string.Join("; ", result.Errors.Select(e => e.Description));

            throw new InvalidOperationException($"Failed to seed demo account '{account}': {errors}");
        }
    }
}
