namespace AdoptAPet.IntegrationTests.Controllers
{
    using AdoptAPet.IntegrationTests.Helpers;
    using Microsoft.AspNetCore.Antiforgery;
    using Microsoft.AspNetCore.Mvc.Testing;
    using Microsoft.Extensions.DependencyInjection;
    using System.Net;
    using System.Text.RegularExpressions;

    public class PetsControllerIntegrationTests : IClassFixture<AuthenticatedWebApplicationFactory>
    {
        private readonly AuthenticatedWebApplicationFactory factory;

        public PetsControllerIntegrationTests(AuthenticatedWebApplicationFactory factory)
        {
            this.factory = factory;
        }

        [Fact]
        public async Task CreatePost_WithoutAntiforgeryToken_ShouldBeRejected()
        {
            // Arrange
            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            using FormUrlEncodedContent content = new FormUrlEncodedContent(
                    new Dictionary<string, string>
                    {
                        ["Species"] = "Dog",
                        ["Description"] = "A friendly dog looking for a home.",
                        ["Location"] = "Sofia"
                    });

            // Act
            HttpResponseMessage response = await client.PostAsync("/Pets/Create", content);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreatePost_WithValidAntiforgeryToken_ShouldNotReturnBadRequest()
        {
            // Arrange
            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Retrieve a valid antiforgery token and its cookie.
            HttpResponseMessage getResponse = await client.GetAsync("/Pets/Create");

            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

            string html = await getResponse.Content.ReadAsStringAsync();

            // Extract the antiforgery token from the rendered form.
            Match match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

            Assert.True(match.Success, "Antiforgery token was not found.");

            string token = WebUtility.HtmlDecode(match.Groups[1].Value);

            using FormUrlEncodedContent content = new FormUrlEncodedContent(
                    new Dictionary<string, string>
                    {
                        ["__RequestVerificationToken"] = token,
                        ["Name"] = "Test Dog",
                        ["Species"] = "Dog",
                        ["Description"] = "A friendly dog looking for a home.",
                        ["Location"] = "Sofia"
                    });

            // Act
            HttpResponseMessage response = await client.PostAsync("/Pets/Create", content);

            // Assert
            Assert.NotEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }
}