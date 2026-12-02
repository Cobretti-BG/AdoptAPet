namespace AdoptAPet.Web.Tests.ViewModels.AdoptionRequests
{
    using System.ComponentModel.DataAnnotations;

    using Web.ViewModels.AdoptionRequests;

    public class CreateAdoptionRequestViewModelTests
    {
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-100)]
        public void Validate_WhenPetIdIsInvalid_ShouldReturnPetIdError(int invalidPetId)
        {
            // Arrange
            CreateAdoptionRequestViewModel model = new CreateAdoptionRequestViewModel
                {
                    PetId = invalidPetId,
                    Message = "I would love to adopt this lovely pet."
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

            Assert.Contains(validationResults, result => result.MemberNames.Contains(nameof(CreateAdoptionRequestViewModel.PetId)));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Validate_WhenMessageIsMissing_ShouldReturnMessageError(string? invalidMessage)
        {
            // Arrange
            CreateAdoptionRequestViewModel model = new CreateAdoptionRequestViewModel
                {
                    PetId = 1,
                    Message = invalidMessage!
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

            Assert.Contains(validationResults, result => result.MemberNames.Contains(nameof(CreateAdoptionRequestViewModel.Message)));
        }


        [Theory]
        [InlineData(9)]
        [InlineData(1001)]
        public void Validate_WhenMessageLengthIsInvalid_ShouldReturnMessageError(int messageLength)
        {
            // Arrange
            CreateAdoptionRequestViewModel model = new CreateAdoptionRequestViewModel
                {
                    PetId = 1,
                    Message = new string('A', messageLength)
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

            Assert.Contains(validationResults, result => result.MemberNames.Contains(nameof(CreateAdoptionRequestViewModel.Message)));
        }

        [Theory]
        [InlineData(10)]
        [InlineData(1000)]
        public void Validate_WhenMessageLengthIsWithinBoundaries_ShouldPassValidation(int messageLength)
        {
            // Arrange
            CreateAdoptionRequestViewModel model = new CreateAdoptionRequestViewModel
                {
                    PetId = 1,
                    Message = new string('A', messageLength)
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

    }
}