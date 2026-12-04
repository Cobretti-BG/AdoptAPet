namespace AdoptAPet.IntegrationTests.Controllers
{
    using System.Net;

    using Helpers;

    public class HomeControllerIntegrationTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory factory;

        public HomeControllerIntegrationTests(CustomWebApplicationFactory factory)
        {
            this.factory = factory;
        }

        [Fact]
        public async Task Index_WhenRequested_ShouldReturnSuccess()
        {
            // Arrange
            using HttpClient client = factory.CreateClient();

            // Act
            HttpResponseMessage response = await client.GetAsync("/");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}