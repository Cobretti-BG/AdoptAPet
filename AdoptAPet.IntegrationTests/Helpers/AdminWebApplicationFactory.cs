namespace AdoptAPet.IntegrationTests.Helpers
{
    using Microsoft.AspNetCore.Authentication;
    using Microsoft.AspNetCore.Hosting;
    using Microsoft.AspNetCore.TestHost;
    using Microsoft.Extensions.DependencyInjection;

    using IntegrationTests.Authentication;
    public class AdminWebApplicationFactory : AuthenticatedWebApplicationFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);

            builder.ConfigureTestServices(services =>
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthHandler.AdminSchemeName;

                    options.DefaultChallengeScheme = TestAuthHandler.AdminSchemeName;

                    options.DefaultForbidScheme = TestAuthHandler.AdminSchemeName;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.AdminSchemeName, options => { });
            });
        }
    }
}
