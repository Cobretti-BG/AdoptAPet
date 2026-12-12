namespace AdoptAPet.Web.Infrastructure.Extensions
{
    using AdoptAPet.Services.Common;
    using AdoptAPet.Services.Core;
    
    using Data;
    using Data.Models;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Services.Common.Contracts;
    using Services.Core.Services;

    public static class ServiceCollectionExtension
    {
        public static IServiceCollection AddApplicationDbContext(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            string connectionString =
                configuration.GetConnectionString("SqlServerConnection")
                ?? throw new InvalidOperationException(
                    "Connection string 'SqlServerConnection' not found.");

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));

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

            return services;
        }

        public static IServiceCollection AddApplicationServices(
            this IServiceCollection services)
        {
            services.AddScoped<IPetService, PetService>();
            services.AddScoped<IAdoptionRequestService, AdoptionRequestService>();
            services.AddScoped<IPetModerationService, PetModerationService>();
            services.AddScoped<IAdminStatisticsService, AdminStatisticsService>();

            return services;
        }
    }
}