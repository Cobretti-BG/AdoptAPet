namespace AdoptAPet.Web.Tests.ViewModels.Pets
{
    using System.ComponentModel.DataAnnotations;
    
    using Data.Models.Enums;
    
    using Web.ViewModels.Pets;

    public class PetFormViewModelTests
    {
        [Fact]
        public void Validate_WhenRequiredFieldsAreMissing_ShouldReturnValidationErrors()
        {
            // Arrange
            PetFormViewModel model = new PetFormViewModel();

            List<ValidationResult> validationResults = new List<ValidationResult>();

            ValidationContext validationContext = new ValidationContext(model);

            // Act
            bool isValid = Validator.TryValidateObject(
                model,
                validationContext,
                validationResults,
                validateAllProperties: true);

            // Assert
            Assert.False(isValid);

            Assert.Contains(validationResults, result => result.MemberNames.Contains(nameof(PetFormViewModel.Species)));

            Assert.Contains(validationResults, result => result.MemberNames.Contains(nameof(PetFormViewModel.Description)));

            Assert.Contains(validationResults, result => result.MemberNames.Contains(nameof(PetFormViewModel.Location)));
        }

        [Fact]
        public void Validate_WhenAllFieldsAreValid_ShouldPassValidation()
        {
            // Arrange
            PetFormViewModel model = new PetFormViewModel
            {
                Name = "Buddy",
                Species = "Dog",
                Breed = "Labrador",
                Gender = PetGender.Male,
                DateOfBirth = DateTime.UtcNow.Date.AddYears(-2),
                Color = "Golden",
                Description = "A friendly dog looking for a loving home.",
                Location = "Sofia",
                ImageUrl = "https://example.com/buddy.jpg"
            };

            List<ValidationResult> validationResults = new List<ValidationResult>();

            ValidationContext validationContext = new ValidationContext(model);

            // Act
            bool isValid = Validator.TryValidateObject(
                model,
                validationContext,
                validationResults,
                validateAllProperties: true);

            // Assert
            Assert.True(isValid);
            Assert.Empty(validationResults);
        }

        [Theory]
        [InlineData("ftp://example.com/image.jpg")]
        [InlineData("not-a-valid-url")]
        [InlineData("/images/buddy.jpg")]
        public void Validate_WhenImageUrlIsInvalid_ShouldReturnImageUrlError(string invalidUrl)
        {
            // Arrange
            PetFormViewModel model = new PetFormViewModel
            {
                Name = "Buddy",
                Species = "Dog",
                Description = "A friendly dog looking for a loving home.",
                Location = "Sofia",
                ImageUrl = invalidUrl
            };

            List<ValidationResult> validationResults = new List<ValidationResult>();

            ValidationContext validationContext = new ValidationContext(model);

            // Act
            bool isValid = Validator.TryValidateObject(
                model,
                validationContext,
                validationResults,
                validateAllProperties: true);

            // Assert
            Assert.False(isValid);

            Assert.Contains(validationResults, result => result.MemberNames.Contains(nameof(PetFormViewModel.ImageUrl)));
        }

        [Fact]
        public void Validate_WhenDateOfBirthIsInFuture_ShouldReturnDateOfBirthError()
        {
            // Arrange
            PetFormViewModel model = new PetFormViewModel
            {
                Name = "Buddy",
                Species = "Dog",
                Description = "A friendly dog looking for a loving home.",
                Location = "Sofia",
                DateOfBirth = DateTime.UtcNow.Date.AddDays(7)
            };

            List<ValidationResult> validationResults = new List<ValidationResult>();

            ValidationContext validationContext = new ValidationContext(model);

            // Act
            bool isValid = Validator.TryValidateObject(
                model,
                validationContext,
                validationResults,
                validateAllProperties: true);

            // Assert
            Assert.False(isValid);

            Assert.Contains(validationResults, result => result.MemberNames.Contains(nameof(PetFormViewModel.DateOfBirth)));
        }

        [Fact]
        public void PropertySetters_WhenValuesContainWhitespace_ShouldNormalizeStrings()
        {
            // Arrange & Act
            PetFormViewModel model = new PetFormViewModel
            {
                Name = "  Buddy  ",
                Species = "  Dog  ",
                Breed = "   ",
                Color = "  Golden  ",
                Description = "  A friendly dog looking for a home.  ",
                Location = "  Sofia  ",
                ImageUrl = "   "
            };

            // Assert
            Assert.Equal("Buddy", model.Name);
            Assert.Equal("Dog", model.Species);
            Assert.Null(model.Breed);
            Assert.Equal("Golden", model.Color);
            Assert.Equal("A friendly dog looking for a home.", model.Description);
            Assert.Equal("Sofia", model.Location);
            Assert.Null(model.ImageUrl);
        }

    }
}
