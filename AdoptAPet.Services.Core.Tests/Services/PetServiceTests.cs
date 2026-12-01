namespace AdoptAPet.Services.Core.Tests.Services
{
    using AdoptAPet.Common;
    using AdoptAPet.Data;
    using AdoptAPet.Data.Models;
    using AdoptAPet.Data.Models.Enums;
    using AdoptAPet.Service.DTOs;
    using AdoptAPet.Service.Results;
    using AdoptAPet.Service.Services;
    using AdoptAPet.Services.Core.Tests.Helpers;
    using Microsoft.EntityFrameworkCore;

    public class PetServiceTests
    {
        [Fact]
        public async Task CreateAsync_WithMissingOwnerId_ShouldReturnUserNotAuthenticated()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetService service = new PetService(database.Context);

            CreatePetDto dto = new CreatePetDto
            {
                Species = "Dog",
                Description = "A friendly dog looking for a loving home.",
                Location = "Sofia"
            };

            // Act
            var result = await service.CreateAsync(dto, string.Empty);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(
                ServiceErrorKeys.UserNotAuthenticated,
                result.ErrorKey);
        }

        [Fact]
        public async Task CreateAsync_WithValidData_ShouldSaveAvailablePet()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser owner = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "petowner@test.com",
                Email = "petowner@test.com"
            };

            database.Context.Users.Add(owner);
            await database.Context.SaveChangesAsync();

            PetService service = new PetService(database.Context);

            CreatePetDto dto = new CreatePetDto
            {
                Name = "  Buddy  ",
                Species = "  Dog  ",
                Description = "  A friendly dog looking for a loving home.  ",
                Location = "  Sofia  ",
                Gender = PetGender.Male
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, owner.Id);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.True(result.Data > 0);


            using ApplicationDbContext verificationContext = database.CreateContext();

            Pet? savedPet = await verificationContext.Pets
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == result.Data);


            Assert.NotNull(savedPet);

            Assert.Equal("Buddy", savedPet.Name);
            Assert.Equal("Dog", savedPet.Species);
            Assert.Equal("A friendly dog looking for a loving home.", savedPet.Description);
            Assert.Equal("Sofia", savedPet.Location);
            Assert.Equal(PetGender.Male, savedPet.Gender);
            Assert.Equal(PetStatus.Available, savedPet.Status);
            Assert.Equal(owner.Id, savedPet.OwnerId);
        }

        [Fact]
        public async Task UpdateAsync_WhenUserIsNotOwner_ShouldReturnUnauthorized()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser owner = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "owner@test.com",
                Email = "owner@test.com"
            };

            ApplicationUser otherUser = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "otheruser@test.com",
                Email = "otheruser@test.com"
            };

            database.Context.Users.AddRange(owner, otherUser);

            Pet pet = new Pet
            {
                Name = "Buddy",
                Species = "Dog",
                Description = "A friendly dog looking for a home.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id,
                CreatedOn = DateTime.UtcNow
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            PetService service = new PetService(database.Context);

            UpdatePetDto dto = new UpdatePetDto
            {
                Name = "Changed Name",
                Species = "Cat",
                Description = "An unauthorized change to the pet listing.",
                Location = "Plovdiv",
                Gender = PetGender.Unknown
            };

            // Act
            ServiceResult result = await service.UpdateAsync(
                pet.Id,
                dto,
                otherUser.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(
                ServiceErrorKeys.Unauthorized,
                result.ErrorKey);


            using ApplicationDbContext verificationContext = database.CreateContext();

            Pet? savedPet = await verificationContext.Pets
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == pet.Id);


            Assert.NotNull(savedPet);
            Assert.Equal("Buddy", savedPet.Name);
            Assert.Equal("Dog", savedPet.Species);
            Assert.Equal("Sofia", savedPet.Location);
            Assert.Equal(owner.Id, savedPet.OwnerId);
        }

        [Fact]
        public async Task UpdateAsync_WhenPetIsAdopted_ShouldReturnPetNotAvailable()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser owner = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "owner@test.com",
                Email = "owner@test.com"
            };

            database.Context.Users.Add(owner);

            Pet pet = new Pet
            {
                Name = "Buddy",
                Species = "Dog",
                Description = "A friendly dog who found a loving home.",
                Location = "Sofia",
                Status = PetStatus.Adopted,
                OwnerId = owner.Id,
                CreatedOn = DateTime.UtcNow
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            PetService service = new PetService(database.Context);

            UpdatePetDto dto = new UpdatePetDto
            {
                Name = "Updated Buddy",
                Species = "Dog",
                Description = "An attempt to change an adopted pet listing.",
                Location = "Plovdiv",
                Gender = PetGender.Male
            };

            // Act
            var result = await service.UpdateAsync(
                pet.Id,
                dto,
                owner.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(
                ServiceErrorKeys.PetNotAvailable,
                result.ErrorKey);

            using ApplicationDbContext verificationContext = database.CreateContext();

            Pet? savedPet = await verificationContext.Pets
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == pet.Id);

            Assert.NotNull(savedPet);
            Assert.Equal("Buddy", savedPet.Name);
            Assert.Equal("Sofia", savedPet.Location);
            Assert.Equal(PetStatus.Adopted, savedPet.Status);
        }

        [Fact]
        public async Task DeleteAsync_WhenPetHasPendingRequests_ShouldFail()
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

            Pet pet = new Pet
            {
                Name = "Buddy",
                Species = "Dog",
                Description = "A friendly dog looking for a home.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id,
                CreatedOn = DateTime.UtcNow
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            AdoptionRequest request = new AdoptionRequest
            {
                PetId = pet.Id,
                ApplicantId = applicant.Id,
                Message = "I would love to adopt Buddy.",
                Status = AdoptionRequestStatus.Pending,
                CreatedOn = DateTime.UtcNow
            };

            database.Context.AdoptionRequests.Add(request);
            await database.Context.SaveChangesAsync();

            PetService service = new PetService(database.Context);

            // Act
            ServiceResult result = await service.DeleteAsync(pet.Id, owner.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(
                ServiceErrorKeys.PetHasAdoptionRequests,
                result.ErrorKey);

            using ApplicationDbContext verificationContext = database.CreateContext();

            bool petStillExists = await verificationContext.Pets
                .AnyAsync(p => p.Id == pet.Id);

            bool requestStillExists = await verificationContext.AdoptionRequests
                .AnyAsync(r => r.Id == request.Id);

            Assert.True(petStillExists);
            Assert.True(requestStillExists);
        }

        [Fact]
        public async Task DeleteAsync_WhenOwnerDeletesPetWithoutRequests_ShouldSucceed()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser owner = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "owner@test.com",
                Email = "owner@test.com"
            };

            database.Context.Users.Add(owner);

            Pet pet = new Pet
            {
                Name = "Buddy",
                Species = "Dog",
                Description = "A friendly dog looking for a home.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id,
                CreatedOn = DateTime.UtcNow
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            PetService service = new PetService(database.Context);

            // Act
            ServiceResult result = await service.DeleteAsync(pet.Id, owner.Id);

            // Assert
            Assert.True(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            bool petStillExists = await verificationContext.Pets
                .AnyAsync(p => p.Id == pet.Id);

            Assert.False(petStillExists);
        }

    }
}