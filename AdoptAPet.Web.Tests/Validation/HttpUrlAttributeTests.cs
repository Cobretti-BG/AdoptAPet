
namespace AdoptAPet.Web.Tests.Validation
{
    using Web.ViewModels.Validation;

    public class HttpUrlAttributeTests
    {
        [Theory]
        [InlineData("https://example.com/image.jpg", true)]
        [InlineData("http://example.com/image.png", true)]
        [InlineData("  https://example.com/pet.jpg  ", true)]
        [InlineData(null, true)]
        [InlineData("", true)]
        [InlineData("   ", true)]
        [InlineData("ftp://example.com/image.jpg", false)]
        [InlineData("file:///C:/images/pet.jpg", false)]
        [InlineData("not-a-url", false)]
        [InlineData("/images/pet.jpg", false)]
        public void IsValid_WithDifferentUrls_ShouldReturnExpectedResult(string? url, bool expectedResult)
        {
            // Arrange
            HttpUrlAttribute attribute = new HttpUrlAttribute();

            // Act
            bool result = attribute.IsValid(url);

            // Assert
            Assert.Equal(expectedResult, result);
        }
    }
}