
namespace AdoptAPet.IntegrationTests.Helpers
{
    using Microsoft.AspNetCore.Hosting;
    using Microsoft.AspNetCore.TestHost;
    using Microsoft.Extensions.DependencyInjection;

    using TestControllers;
    public class ExceptionWebApplicationFactory
        : CustomWebApplicationFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);

            builder.ConfigureTestServices(services =>
            {
                services.AddControllersWithViews()
                    .AddApplicationPart(typeof(TestExceptionController).Assembly);
            });
        }
    }
}