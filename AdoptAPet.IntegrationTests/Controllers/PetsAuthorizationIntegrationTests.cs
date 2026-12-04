namespace AdoptAPet.IntegrationTests.Controllers
{
    using System.Net;

    using Microsoft.AspNetCore.Mvc.Testing;

    using AdoptAPet.IntegrationTests.Helpers;
    public class PetsAuthorizationIntegrationTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory factory;

        public PetsAuthorizationIntegrationTests(CustomWebApplicationFactory factory)
        {
            this.factory = factory;
        }

        [Fact]
        public async Task CreateGet_WhenAnonymous_ShouldRedirectToLogin()
        {
            // Arrange
            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            HttpResponseMessage response = await client.GetAsync("/Pets/Create");

            // Assert
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            Assert.NotNull(response.Headers.Location);

            Assert.Contains(
                "/Identity/Account/Login",
                response.Headers.Location.ToString());
        }
    }
}