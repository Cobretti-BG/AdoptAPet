namespace AdoptAPet.Services.Core.Tests
{
    using Microsoft.EntityFrameworkCore;

    using Data.Models;
    using Data.Models.Enums;

    using Helpers;
    using AdoptAPet.Data;

    public class AdoptionRequestIndexTests
    {
        [Fact]
        public async Task PendingRequests_WhenSameApplicantAndPet_ShouldRejectDuplicate()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();
            await using ApplicationDbContext context = database.CreateContext();

            ApplicationUser owner = new()
            {
                Id = "index-test-owner",
                UserName = "index-owner@test.com",
                Email = "index-owner@test.com"
            };

            ApplicationUser applicant = new()
            {
                Id = "index-test-applicant",
                UserName = "index-applicant@test.com",
                Email = "index-applicant@test.com"
            };

            context.Users.AddRange(owner, applicant);

            Pet pet = new()
            {
                Name = "Luna",
                Species = "Cat",
                Description = "A friendly cat.",
                Location = "Varna",
                OwnerId = owner.Id,
                Status = PetStatus.Available,
                CreatedOn = DateTime.UtcNow
            };

            context.Pets.Add(pet);
            await context.SaveChangesAsync();

            AdoptionRequest firstRequest = new()
            {
                PetId = pet.Id,
                ApplicantId = applicant.Id,
                Message = "My first adoption request.",
                Status = AdoptionRequestStatus.Pending,
                CreatedOn = DateTime.UtcNow
            };

            context.AdoptionRequests.Add(firstRequest);
            await context.SaveChangesAsync();

            await using ApplicationDbContext secondContext = database.CreateContext();

            AdoptionRequest duplicateRequest = new()
            {
                PetId = pet.Id,
                ApplicantId = applicant.Id,
                Message = "My second adoption request.",
                Status = AdoptionRequestStatus.Pending,
                CreatedOn = DateTime.UtcNow
            };

            secondContext.AdoptionRequests.Add(duplicateRequest);

            // Act & Assert
            await Assert.ThrowsAsync<DbUpdateException>(() => secondContext.SaveChangesAsync());

            // Confirm only the original pending request was saved.
            await using ApplicationDbContext verificationContext = database.CreateContext();

            int pendingCount = await verificationContext.AdoptionRequests
                .CountAsync(r =>
                    r.PetId == pet.Id &&
                    r.ApplicantId == applicant.Id &&
                    r.Status == AdoptionRequestStatus.Pending);

            Assert.Equal(1, pendingCount);
        }

        [Theory]
        [InlineData(AdoptionRequestStatus.Rejected)]
        [InlineData(AdoptionRequestStatus.Cancelled)]
        [InlineData(AdoptionRequestStatus.Approved)]
        public async Task PendingRequest_WhenPreviousRequestIsNotPending_ShouldBeAllowed(AdoptionRequestStatus previousStatus)
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            int petId;
            string applicantId = "index-history-applicant";

            await using (ApplicationDbContext setupContext = database.CreateContext())
            {
                ApplicationUser owner = new()
                {
                    Id = "index-history-owner",
                    UserName = "index-history-owner@test.com",
                    Email = "index-history-owner@test.com"
                };

                ApplicationUser applicant = new()
                {
                    Id = applicantId,
                    UserName = "index-history-applicant@test.com",
                    Email = "index-history-applicant@test.com"
                };

                setupContext.Users.AddRange(owner, applicant);

                Pet pet = new()
                {
                    Name = "Bella",
                    Species = "Dog",
                    Description = "A friendly dog.",
                    Location = "Sofia",
                    OwnerId = owner.Id,
                    Status = PetStatus.Available,
                    CreatedOn = DateTime.UtcNow
                };

                setupContext.Pets.Add(pet);
                await setupContext.SaveChangesAsync();

                AdoptionRequest previousRequest = new()
                {
                    PetId = pet.Id,
                    ApplicantId = applicant.Id,
                    Message = "My previous adoption request.",
                    Status = previousStatus,
                    CreatedOn = DateTime.UtcNow.AddDays(-1)
                };

                setupContext.AdoptionRequests.Add(previousRequest);
                await setupContext.SaveChangesAsync();

                petId = pet.Id;
            }

            // Act: Insert a new Pending request for the same pet/applicant.
            await using (ApplicationDbContext secondContext = database.CreateContext())
            {
                AdoptionRequest newRequest = new()
                {
                    PetId = petId,
                    ApplicantId = applicantId,
                    Message = "I would like to apply again.",
                    Status = AdoptionRequestStatus.Pending,
                    CreatedOn = DateTime.UtcNow
                };

                secondContext.AdoptionRequests.Add(newRequest);

                await secondContext.SaveChangesAsync();
            }

            // Assert
            await using var verificationContext = database.CreateContext();

            List<AdoptionRequest> savedRequests =
                await verificationContext.AdoptionRequests
                    .Where(r =>
                        r.PetId == petId &&
                        r.ApplicantId == applicantId)
                    .ToListAsync();

            Assert.Equal(2, savedRequests.Count);

            Assert.Single(
                savedRequests,
                r => r.Status == AdoptionRequestStatus.Pending);

            Assert.Single(
                savedRequests,
                r => r.Status == previousStatus);
        }

    }
}