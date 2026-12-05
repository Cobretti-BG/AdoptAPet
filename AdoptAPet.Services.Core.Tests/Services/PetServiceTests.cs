namespace AdoptAPet.Services.Core.Tests.Services
{
    using Microsoft.EntityFrameworkCore;
    
    using Data;
    using Data.Models;
    using Data.Models.Enums;
    
    using Common.DTOs;
    using Common.Results;
    using Common.Errors;
    
    using Core.Services;

    using Helpers;
    using AdoptAPet.Services.Common.Contracts;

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

        [Fact]
        public async Task GetByIdAsync_WhenPetExists_ShouldReturnPetDto()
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
                Breed = "Labrador",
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
            ServiceResult<PetDto> result = await service.GetByIdAsync(pet.Id);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);

            Assert.Equal(pet.Id, result.Data.Id);
            Assert.Equal("Buddy", result.Data.Name);
            Assert.Equal("Dog", result.Data.Species);
            Assert.Equal("Labrador", result.Data.Breed);
            Assert.Equal("Sofia", result.Data.Location);
        }

        [Fact]
        public async Task GetByIdAsync_WhenPetDoesNotExist_ShouldReturnPetNotFound()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetService service = new PetService(database.Context);

            int nonexistentPetId = 9999;

            // Act
            ServiceResult<PetDto> result = await service.GetByIdAsync(nonexistentPetId);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(
                ServiceErrorKeys.PetNotFound,
                result.ErrorKey);
            Assert.Null(result.Data);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-100)]
        public async Task GetByIdAsync_WhenIdIsInvalid_ShouldReturnPetNotFound(int invalidId)
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetService service = new PetService(database.Context);

            // Act
            ServiceResult<PetDto> result = await service.GetByIdAsync(invalidId);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(
                ServiceErrorKeys.PetNotFound,
                result.ErrorKey);
            Assert.Null(result.Data);
        }

        [Fact]
        public async Task GetAvailableAsync_ShouldReturnOnlyAvailablePetsOrderedByNewest()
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

            DateTime now = DateTime.UtcNow;

            Pet oldestAvailablePet = new Pet
            {
                Name = "Buddy",
                Species = "Dog",
                Description = "A friendly dog looking for a home.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id,
                CreatedOn = now.AddDays(-5)
            };

            Pet adoptedPet = new Pet
            {
                Name = "Max",
                Species = "Dog",
                Description = "A dog who has already found a home.",
                Location = "Plovdiv",
                Status = PetStatus.Adopted,
                OwnerId = owner.Id,
                CreatedOn = now.AddDays(-1)
            };

            Pet newestAvailablePet = new Pet
            {
                Name = "Luna",
                Species = "Cat",
                Description = "A lovely cat looking for a home.",
                Location = "Varna",
                Status = PetStatus.Available,
                OwnerId = owner.Id,
                CreatedOn = now
            };

            database.Context.Pets.AddRange(
                oldestAvailablePet,
                adoptedPet,
                newestAvailablePet);

            await database.Context.SaveChangesAsync();

            PetService service = new PetService(database.Context);

            // Act
            ServiceResult<IReadOnlyCollection<PetDto>> result = await service.GetAvailableAsync();

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);

            Assert.Equal(2, result.Data.Count);

            PetDto[] pets = result.Data.ToArray();

            Assert.Equal(newestAvailablePet.Id, pets[0].Id);
            Assert.Equal("Luna", pets[0].Name);

            Assert.Equal(oldestAvailablePet.Id, pets[1].Id);
            Assert.Equal("Buddy", pets[1].Name);

            Assert.DoesNotContain(
                pets,
                p => p.Id == adoptedPet.Id);
        }

        [Fact]
        public async Task GetAvailableAsync_WhenNoAvailablePets_ShouldReturnEmptyCollection()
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

            Pet adoptedPet = new Pet
            {
                Name = "Max",
                Species = "Dog",
                Description = "A dog who has already found a home.",
                Location = "Sofia",
                Status = PetStatus.Adopted,
                OwnerId = owner.Id,
                CreatedOn = DateTime.UtcNow
            };

            database.Context.Pets.Add(adoptedPet);
            await database.Context.SaveChangesAsync();

            PetService service = new PetService(database.Context);

            // Act
            ServiceResult<IReadOnlyCollection<PetDto>> result = await service.GetAvailableAsync();

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);
            Assert.Empty(result.Data);
        }

        [Fact]
        public async Task GetByOwnerAsync_ShouldReturnOnlyOwnersPetsOrderedByNewest()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser owner = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "owner@test.com",
                Email = "owner@test.com"
            };

            ApplicationUser anotherOwner = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "another@test.com",
                Email = "another@test.com"
            };

            database.Context.Users.AddRange(owner, anotherOwner);

            DateTime now = DateTime.UtcNow;

            Pet olderPet = new Pet
            {
                Name = "Buddy",
                Species = "Dog",
                Description = "A friendly dog looking for a home.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id,
                CreatedOn = now.AddDays(-5)
            };

            Pet newerPet = new Pet
            {
                Name = "Luna",
                Species = "Cat",
                Description = "A cat who has found a loving home.",
                Location = "Plovdiv",
                Status = PetStatus.Adopted,
                OwnerId = owner.Id,
                CreatedOn = now.AddDays(-1)
            };

            Pet anotherOwnersPet = new Pet
            {
                Name = "Max",
                Species = "Dog",
                Description = "Another owner's pet.",
                Location = "Varna",
                Status = PetStatus.Available,
                OwnerId = anotherOwner.Id,
                CreatedOn = now
            };

            database.Context.Pets.AddRange(
                olderPet,
                newerPet,
                anotherOwnersPet);

            await database.Context.SaveChangesAsync();

            PetService service = new PetService(database.Context);

            // Act
            ServiceResult<IReadOnlyCollection<PetDto>> result = await service.GetByOwnerAsync(owner.Id);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);
            Assert.Equal(2, result.Data.Count);

            PetDto[] pets = result.Data.ToArray();

            Assert.Equal(newerPet.Id, pets[0].Id);
            Assert.Equal("Luna", pets[0].Name);

            Assert.Equal(olderPet.Id, pets[1].Id);
            Assert.Equal("Buddy", pets[1].Name);

            Assert.DoesNotContain(
                pets,
                p => p.Id == anotherOwnersPet.Id);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task GetByOwnerAsync_WhenOwnerIdIsInvalid_ShouldReturnUserNotAuthenticated(string? invalidOwnerId)
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetService service = new PetService(database.Context);

            // Act
            ServiceResult<IReadOnlyCollection<PetDto>> result = await service.GetByOwnerAsync(invalidOwnerId!);

            // Assert
            Assert.False(result.IsSuccess);

            Assert.Equal(
                ServiceErrorKeys.UserNotAuthenticated,
                result.ErrorKey);

            Assert.Null(result.Data);
        }

        [Fact]
        public async Task GetAllAsync_WhenPetsExist_ShouldReturnAllStatusesAndOwnersOrderedByNewest()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();
            await using ApplicationDbContext context = database.CreateContext();

            ApplicationUser owner1 = new ApplicationUser
            {
                Id = "owner-1",
                UserName = "owner1@test.com",
                Email = "owner1@test.com"
            };

            ApplicationUser owner2 = new ApplicationUser
            {
                Id = "owner-2",
                UserName = "owner2@test.com",
                Email = "owner2@test.com"
            };

            context.Users.AddRange(owner1, owner2);
            await context.SaveChangesAsync();

            Pet olderPet = new Pet
            {
                Name = "Max",
                Species = "Dog",
                Description = "Friendly dog",
                Location = "Sofia",
                OwnerId = "owner-1",
                Status = PetStatus.Available,
                CreatedOn = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            Pet newerPet = new Pet
            {
                Name = "Luna",
                Species = "Cat",
                Description = "Friendly cat",
                Location = "Plovdiv",
                OwnerId = "owner-2",
                Status = PetStatus.Adopted,
                CreatedOn = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            context.Pets.AddRange(olderPet, newerPet);
            await context.SaveChangesAsync();

            IPetService service = new PetService(context);

            // Act
            ServiceResult<IReadOnlyCollection<PetDto>> result = await service.GetAllAsync();

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);

            Assert.Equal(2, result.Data.Count);

            var pets = result.Data.ToList();

            Assert.Equal(newerPet.Id, pets[0].Id);
            Assert.Equal(olderPet.Id, pets[1].Id);

            Assert.Equal(PetStatus.Adopted, pets[0].Status);
            Assert.Equal(PetStatus.Available, pets[1].Status);

            Assert.Equal("owner-2", pets[0].OwnerId);
            Assert.Equal("owner-1", pets[1].OwnerId);
        }

        [Fact]
        public async Task GetAllAsync_WhenNoPetsExist_ShouldReturnEmptyCollection()
        {
            // Arrange
            using var database = new TestDatabaseHelper();
            await using var context = database.CreateContext();

            PetService service = new PetService(context);

            // Act
            ServiceResult<IReadOnlyCollection<PetDto>> result = await service.GetAllAsync();

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);
            Assert.Empty(result.Data);
        }

    }
}