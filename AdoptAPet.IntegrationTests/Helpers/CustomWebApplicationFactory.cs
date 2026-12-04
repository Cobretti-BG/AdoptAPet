namespace AdoptAPet.IntegrationTests.Helpers
{
    using System.Data.Common;

    using Microsoft.AspNetCore.Hosting;
    using Microsoft.AspNetCore.Mvc.Testing;
    using Microsoft.AspNetCore.TestHost;
    using Microsoft.Data.Sqlite;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Infrastructure;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.DependencyInjection.Extensions;
    using Microsoft.Extensions.Hosting;

    using AdoptAPet.Data;

    public class CustomWebApplicationFactory: WebApplicationFactory<AdoptAPet.Web.Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureTestServices(services =>
            {
                // Remove the production DbContext configuration.
                services.RemoveAll<DbContextOptions<ApplicationDbContext>>();

                services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();

                services.RemoveAll<ApplicationDbContext>();

                // Register one SQLite connection for the test host.
                services.AddSingleton<DbConnection>(serviceProvider =>
                {
                    SqliteConnection connection = new SqliteConnection("Data Source=:memory:");

                    connection.Open();

                    return connection;
                });

                // Register the DbContext using SQLite instead of SQL Server.
                services.AddDbContext<ApplicationDbContext>(
                    (serviceProvider, options) =>
                    {
                        DbConnection connection =
                            serviceProvider.GetRequiredService<DbConnection>();

                        options.UseSqlite(connection);
                    });
            });
        }


        protected override IHost CreateHost(IHostBuilder builder)
        {
            // Make the placeholder connection string available
            // before Program.Main() reads its configuration.
            builder.ConfigureHostConfiguration(configuration =>
            {
                configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:SqlServerConnection"] =
                            "Server=127.0.0.1,1;Database=UnusedIntegrationTestDb;" +
                            "User ID=unused;Password=unused;" +
                            "TrustServerCertificate=True;"
                    });
            });

            IHost host = base.CreateHost(builder);

            // Initialize the isolated SQLite test database.
            using IServiceScope scope = host.Services.CreateScope();

            ApplicationDbContext context =
                scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            context.Database.EnsureCreated();

            return host;
        }

    }
}