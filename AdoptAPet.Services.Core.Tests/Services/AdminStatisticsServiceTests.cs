namespace AdoptAPet.Services.Core.Tests
{
    using AdoptAPet.Data;
    using AdoptAPet.Data.Models;
    using AdoptAPet.Data.Models.Enums;
    using Common.DTOs;
    using Helpers;
    using System.Threading.Tasks;
    using Xunit;

    public class AdminStatisticsServiceTests
    {
        [Fact]
        public async Task GetStatisticsAsync_WithEmptyDatabase_ShouldReturnZeros()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            AdminStatisticsService service =
                new AdminStatisticsService(database.Context);

            // Act
            AdminStatisticsDto result =
                await service.GetStatisticsAsync();

            // Assert
            Assert.NotNull(result);

            Assert.Equal(0, result.TotalPets);
            Assert.Equal(0, result.AdoptedPets);
            Assert.Equal(0, result.AvailablePets);
            Assert.Equal(0, result.PendingRequests);
            Assert.Equal(0, result.HiddenPets);
        }

        [Fact]
        public async Task GetStatisticsAsync_WithMixedStatuses_ShouldReturnCorrectCounts()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser owner = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "owner@test.com",
                Email = "owner@test.com"
            };

            ApplicationUser applicant = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "applicant@test.com",
                Email = "applicant@test.com"
            };

            database.Context.Users.AddRange(owner, applicant);

            Pet[] pets =
            {
                CreatePet("Available 1", PetStatus.Available, owner.Id),
                CreatePet("Available 2", PetStatus.Available, owner.Id),
                CreatePet("Available 3", PetStatus.Available, owner.Id),
                CreatePet("Adopted 1", PetStatus.Adopted, owner.Id),
                CreatePet("Adopted 2", PetStatus.Adopted, owner.Id),
                CreatePet("Hidden 1", PetStatus.Hidden, owner.Id)
            };

            database.Context.Pets.AddRange(pets);
            await database.Context.SaveChangesAsync();

            AdoptionRequest[] requests =
            {
                 CreateRequest(pets[0].Id, applicant.Id, AdoptionRequestStatus.Pending),

                 CreateRequest(pets[1].Id, applicant.Id, AdoptionRequestStatus.Pending),

                 CreateRequest(pets[3].Id, applicant.Id, AdoptionRequestStatus.Approved),

                 CreateRequest(pets[4].Id, applicant.Id, AdoptionRequestStatus.Rejected)
             };

            database.Context.AdoptionRequests.AddRange(requests);
            await database.Context.SaveChangesAsync();

            using ApplicationDbContext context = database.CreateContext();

            AdminStatisticsService service = new AdminStatisticsService(context);

            // Act
            AdminStatisticsDto result = await service.GetStatisticsAsync();

            // Assert
            Assert.Equal(6, result.TotalPets);
            Assert.Equal(2, result.AdoptedPets);
            Assert.Equal(3, result.AvailablePets);
            Assert.Equal(2, result.PendingRequests);
            Assert.Equal(1, result.HiddenPets);
        }

        
        
        
        private static Pet CreatePet(string name, PetStatus status, string ownerId)
        {
            return new Pet
            {
                Name = name,
                Species = "Dog",
                Description = "A friendly dog looking for a loving home.",
                Location = "Sofia",
                Status = status,
                OwnerId = ownerId,
                CreatedOn = DateTime.UtcNow
            };
        }

        private static AdoptionRequest CreateRequest(int petId, string applicantId, AdoptionRequestStatus status)
        {
            return new AdoptionRequest
            {
                PetId = petId,
                ApplicantId = applicantId,
                Message = "I would love to adopt this pet.",
                Status = status,
                CreatedOn = DateTime.UtcNow
            };
        }
    }
}
