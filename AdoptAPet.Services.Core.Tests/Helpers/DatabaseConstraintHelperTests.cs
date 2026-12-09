namespace AdoptAPet.Services.Core.Tests.Helpers
{
    using Microsoft.EntityFrameworkCore;

    using Data.Models;
    using Data.Models.Enums;

    using AdoptAPet.Services.Core.Helpers;
    using AdoptAPet.Data;

    public class DatabaseConstraintHelperTests
    {
        [Fact]
        public async Task IsUniqueConstraintViolation_WhenDuplicatePendingRequest_ShouldReturnTrue()
        {
            // Arrange
            using var database = new TestDatabaseHelper();

            int petId;
            string applicantId = "constraint-test-applicant";

            await using (var setupContext = database.CreateContext())
            {
                ApplicationUser owner = new()
                {
                    Id = "constraint-test-owner",
                    UserName = "constraint-owner@test.com",
                    Email = "constraint-owner@test.com"
                };

                ApplicationUser applicant = new()
                {
                    Id = applicantId,
                    UserName = "constraint-applicant@test.com",
                    Email = "constraint-applicant@test.com"
                };

                setupContext.Users.AddRange(owner, applicant);

                Pet pet = new()
                {
                    Name = "Luna",
                    Species = "Cat",
                    Description = "A friendly cat.",
                    Location = "Varna",
                    Status = PetStatus.Available,
                    OwnerId = owner.Id,
                    CreatedOn = DateTime.UtcNow
                };

                setupContext.Pets.Add(pet);
                await setupContext.SaveChangesAsync();

                AdoptionRequest firstRequest = new()
                {
                    PetId = pet.Id,
                    ApplicantId = applicant.Id,
                    Message = "My first adoption request.",
                    Status = AdoptionRequestStatus.Pending,
                    CreatedOn = DateTime.UtcNow
                };

                setupContext.AdoptionRequests.Add(firstRequest);
                await setupContext.SaveChangesAsync();

                petId = pet.Id;
            }

            // Act: Insert a duplicate directly, bypassing service validation.
            await using var duplicateContext = database.CreateContext();

            AdoptionRequest duplicateRequest = new()
            {
                PetId = petId,
                ApplicantId = applicantId,
                Message = "My duplicate adoption request.",
                Status = AdoptionRequestStatus.Pending,
                CreatedOn = DateTime.UtcNow
            };

            duplicateContext.AdoptionRequests.Add(duplicateRequest);

            DbUpdateException exception =
                await Assert.ThrowsAsync<DbUpdateException>(
                    () => duplicateContext.SaveChangesAsync());

            // Assert
            bool isUniqueViolation =
                DatabaseConstraintHelper.IsUniqueConstraintViolation(exception);

            Assert.True(isUniqueViolation);
        }

        [Fact]
        public async Task IsUniqueConstraintViolation_WhenForeignKeyViolation_ShouldReturnFalse()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();
            await using ApplicationDbContext context = database.CreateContext();

            // Neither the pet nor the applicant exists.
            AdoptionRequest request = new()
            {
                PetId = 999999,
                ApplicantId = "nonexistent-applicant",
                Message = "This request references nonexistent records.",
                Status = AdoptionRequestStatus.Pending,
                CreatedOn = DateTime.UtcNow
            };

            context.AdoptionRequests.Add(request);

            // Act
            DbUpdateException exception = await Assert.ThrowsAsync<DbUpdateException>(
                    () => context.SaveChangesAsync());

            bool isUniqueViolation = DatabaseConstraintHelper.IsUniqueConstraintViolation(exception);

            // Assert
            Assert.False(isUniqueViolation);
        }
    }
}