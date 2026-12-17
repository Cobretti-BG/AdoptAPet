namespace AdoptAPet.Web.Infrastructure.Extensions
{
    using Microsoft.AspNetCore.Identity;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;

    using Services.Common;
    using Services.Core;
    using Services.Common.Contracts;
    using Services.Core.Services;
    
    using Data;
    using Data.Models;

    public static class ServiceCollectionExtension
    {
        public static IServiceCollection AddApplicationDbContext(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            string connectionString =
                configuration.GetConnectionString("SqlServerConnection")
                ?? throw new InvalidOperationException("Connection string 'SqlServerConnection' not found.");

            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));

            return services;
        }



        public static IServiceCollection AddApplicationIdentity(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddDefaultIdentity<ApplicationUser>()
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            services.Configure<IdentityOptions>(
                configuration.GetSection("IdentitySettings"));

            services.ConfigureApplicationCookie(options =>
            {
                options.AccessDeniedPath = "/Home/AccessDenied";
            });

            return services;
        }

        public static IServiceCollection AddApplicationServices(
            this IServiceCollection services)
        {
            services.AddScoped<IPetService, PetService>();
            services.AddScoped<IAdoptionRequestService, AdoptionRequestService>();
            services.AddScoped<IPetModerationService, PetModerationService>();
            services.AddScoped<IAdminStatisticsService, AdminStatisticsService>();
            services.AddScoped<IPetFavoriteService, PetFavoriteService>();
            services.AddScoped<IPetReportService, PetReportService>();

            return services;
        }
    }
}