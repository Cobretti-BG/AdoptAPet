namespace AdoptAPet.IntegrationTests.Areas.Admin
{
    using System.Net;

    using AdoptAPet.IntegrationTests.Helpers;
    using Microsoft.AspNetCore.Mvc.Testing;

    public class AdminAuthorizationIntegrationTests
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
            HttpResponseMessage response = await client.GetAsync("/Admin");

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
            HttpResponseMessage response = await client.GetAsync("/Admin");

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
            HttpResponseMessage response = await client.GetAsync("/Admin");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task Index_WhenAdministrator_ShouldDisplayStatistics()
        {
            // Arrange
            using AdminWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            HttpResponseMessage response = await client.GetAsync("/Admin");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            string html = await response.Content.ReadAsStringAsync();

            Assert.Contains("Administration Dashboard", html);
            Assert.Contains("Platform statistics", html);

            Assert.Contains("Total pets listed", html);
            Assert.Contains("Success stories", html);
            Assert.Contains("Available pets", html);
            Assert.Contains("Pending requests", html);
            Assert.Contains("Hidden listings", html);

            Assert.Contains("Manage Pets", html);
        }

    }
}