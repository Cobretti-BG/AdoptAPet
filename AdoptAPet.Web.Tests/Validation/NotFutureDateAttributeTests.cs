
namespace AdoptAPet.Web.Tests.Validation
{
    using Web.ViewModels.Validation;

    public class NotFutureDateAttributeTests
    {
        [Fact]
        public void IsValid_WhenDateIsNull_ShouldReturnTrue()
        {
            // Arrange
            NotFutureDateAttribute attribute = new NotFutureDateAttribute();

            // Act
            bool result = attribute.IsValid(null);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public void IsValid_WhenDateIsInPast_ShouldReturnTrue()
        {
            // Arrange
            NotFutureDateAttribute attribute = new NotFutureDateAttribute();

            DateTime pastDate = DateTime.UtcNow.Date.AddYears(-2);

            // Act
            bool result = attribute.IsValid(pastDate);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public void IsValid_WhenDateIsToday_ShouldReturnTrue()
        {
            // Arrange
            NotFutureDateAttribute attribute = new NotFutureDateAttribute();

            DateTime today = DateTime.UtcNow.Date;

            // Act
            bool result = attribute.IsValid(today);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public void IsValid_WhenDateIsInFuture_ShouldReturnFalse()
        {
            // Arrange
            NotFutureDateAttribute attribute = new NotFutureDateAttribute();

            DateTime futureDate = DateTime.UtcNow.Date.AddDays(1);

            // Act
            bool result = attribute.IsValid(futureDate);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public void IsValid_WhenValueIsNotDateTime_ShouldReturnFalse()
        {
            // Arrange
            NotFutureDateAttribute attribute = new NotFutureDateAttribute();

            // Act
            bool result = attribute.IsValid("pet-birthday");

            // Assert
            Assert.False(result);
        }
    }
}
