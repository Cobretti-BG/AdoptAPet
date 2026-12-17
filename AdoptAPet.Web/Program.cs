namespace AdoptAPet.Web
{
    using Infrastructure.Extensions;
    using Infrastructure.Seeding;
    using Microsoft.AspNetCore.Diagnostics;
    using Microsoft.AspNetCore.Mvc;

    public class Program
    {
        public static async Task Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddApplicationDbContext(builder.Configuration);
            builder.Services.AddApplicationIdentity(builder.Configuration);
            builder.Services.AddDatabaseDeveloperPageExceptionFilter();
            builder.Services.AddControllersWithViews(options =>
            {
                options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
            });


            builder.Services.AddApplicationServices();

            WebApplication app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }


            app.UseHttpsRedirection();

            // Re-execute the MVC pipeline to display custom 404 page.
            app.UseStatusCodePagesWithReExecute("/Home/NotFoundPage");

            // Only apply the custom status page to HTTP 404 responses.
            app.Use(async (context, next) =>
            {
                await next();

                if (context.Response.StatusCode != StatusCodes.Status404NotFound)
                {
                    IStatusCodePagesFeature? feature = context.Features.Get<IStatusCodePagesFeature>();

                    if (feature != null)
                    {
                        feature.Enabled = false;
                    }
                }
            });

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.MapRazorPages()
               .WithStaticAssets();

            // Initialize Identity roles in the application database.
            // Integration tests initialize their own isolated database.

            if (!app.Environment.IsEnvironment("Testing"))
            {
                await IdentityRoleSeeder.SeedRolesAsync(app.Services);

                await IdentityAdminSeeder.SeedAdminAsync(app.Services, app.Configuration);

                if (app.Environment.IsDevelopment())
                {
                    await DemoAccountSeeder.SeedAsync(app.Services, app.Configuration);
                    await DemoPetSeeder.SeedAsync(app.Services);
                }
            }

            app.Run();
        }
    }
}