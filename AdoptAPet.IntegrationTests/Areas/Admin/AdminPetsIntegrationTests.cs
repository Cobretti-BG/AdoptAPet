
namespace AdoptAPet.IntegrationTests.Areas.Admin
{
    using System.Net;

    using AdoptAPet.IntegrationTests.Helpers;
    using Microsoft.AspNetCore.Mvc.Testing;

    public class AdminPetsIntegrationTests
    {
        [Fact]
        public async Task Index_WhenAnonymous_ShouldRedirectToLogin()
        {
            // Arrange
            using CustomWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            using HttpResponseMessage response = await client.GetAsync("/Admin/Pets");

            // Assert
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.NotNull(response.Headers.Location);

            Assert.Contains("/Identity/Account/Login", response.Headers.Location.ToString());
        }

        [Fact]
        public async Task Index_WhenRegularUser_ShouldBeForbidden()
        {
            // Arrange
            using AuthenticatedWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            using HttpResponseMessage response = await client.GetAsync("/Admin/Pets");

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task Index_WhenAdministrator_ShouldReturnSuccess()
        {
            // Arrange
            using AdminWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            using HttpResponseMessage response = await client.GetAsync("/Admin/Pets");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
