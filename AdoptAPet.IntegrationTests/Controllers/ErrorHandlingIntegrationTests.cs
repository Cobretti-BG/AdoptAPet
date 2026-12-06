namespace AdoptAPet.IntegrationTests.Controllers
{
    using System.Net;

    using AdoptAPet.IntegrationTests.Helpers;

    using Microsoft.AspNetCore.Mvc.Testing;

    public class ErrorHandlingIntegrationTests
    {
        [Fact]
        public async Task UnknownUrl_ShouldReturnCustom404Page()
        {
            // Arrange
            using CustomWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            using HttpResponseMessage response = await client.GetAsync("/ThisPageDoesNotExist");

            string html = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            Assert.Contains("Oops! This page wandered off.", html);

            Assert.Contains("Browse pets", html);
        }

        [Fact]
        public async Task AdminArea_WhenRegularUser_ShouldReturn403Without404Page()
        {
            // Arrange
            using AuthenticatedWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            using HttpResponseMessage response = await client.GetAsync("/Admin");

            string html = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

            Assert.DoesNotContain("Oops! This page wandered off.", html);
        }


        [Fact]
        public async Task UnhandledException_ShouldReturnCustom500Page()
        {
            // Arrange
            using ExceptionWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            using HttpResponseMessage response = await client.GetAsync("/TestException/Throw");

            string html = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

            Assert.Contains("Oops! Something went wrong.", html);

            Assert.DoesNotContain("SensitiveTestExceptionDetails123", html);
        }
    }
}