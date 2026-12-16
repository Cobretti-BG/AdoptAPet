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
    using Microsoft.AspNetCore.Mvc.RazorPages;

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

        [Fact]
        public async Task SearchAsync_WhenSearchingByName_ShouldReturnMatchingPets()
        {
            // Arrange
            using var database = new TestDatabaseHelper();
            await using var context = database.CreateContext();

            ApplicationUser owner = new ApplicationUser
            {
                Id = "search-owner",
                UserName = "searchowner@test.com",
                Email = "searchowner@test.com"
            };

            context.Users.Add(owner);
            await context.SaveChangesAsync();

            context.Pets.AddRange(
                new Pet
                {
                    Name = "Luna",
                    Species = "Cat",
                    Description = "Friendly cat",
                    Location = "Sofia",
                    OwnerId = owner.Id,
                    Status = PetStatus.Available,
                    CreatedOn = DateTime.UtcNow
                },
                new Pet
                {
                    Name = "Max",
                    Species = "Dog",
                    Description = "Friendly dog",
                    Location = "Plovdiv",
                    OwnerId = owner.Id,
                    Status = PetStatus.Available,
                    CreatedOn = DateTime.UtcNow
                });

            await context.SaveChangesAsync();

            PetService service = new PetService(context);

            PetSearchQueryDto query = new PetSearchQueryDto
            {
                SearchTerm = "Luna"
            };

            // Act
            ServiceResult<PagedResult<PetDto>> result = await service.SearchAsync(query);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);

            Assert.Single(result.Data.Items);
            Assert.Equal("Luna", result.Data.Items.Single().Name);
            Assert.Equal(1, result.Data.TotalCount);
        }

        [Fact]
        public async Task SearchAsync_WhenPaginated_ShouldReturnCorrectPage()
        {
            // Arrange
            using var database = new TestDatabaseHelper();
            await using var context = database.CreateContext();

            ApplicationUser owner = new ApplicationUser
            {
                Id = "pagination-owner",
                UserName = "paginationowner@test.com",
                Email = "paginationowner@test.com"
            };

            context.Users.Add(owner);
            await context.SaveChangesAsync();

            DateTime baseDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            for (int i = 1; i <= 15; i++)
            {
                context.Pets.Add(new Pet
                {
                    Name = $"Pet {i}",
                    Species = "Dog",
                    Description = "Friendly dog",
                    Location = "Sofia",
                    OwnerId = owner.Id,
                    Status = PetStatus.Available,
                    CreatedOn = baseDate.AddDays(i)
                });
            }

            await context.SaveChangesAsync();

            PetService service = new PetService(context);

            PetSearchQueryDto query = new PetSearchQueryDto
            {
                PageNumber = 2,
                PageSize = 10
            };

            // Act
            ServiceResult<PagedResult<PetDto>> result = await service.SearchAsync(query);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);

            Assert.Equal(15, result.Data.TotalCount);
            Assert.Equal(2, result.Data.TotalPages);
            Assert.Equal(2, result.Data.PageNumber);
            Assert.Equal(10, result.Data.PageSize);

            Assert.Equal(5, result.Data.Items.Count);

            Assert.Equal(
                new[] { "Pet 5", "Pet 4", "Pet 3", "Pet 2", "Pet 1" },
                result.Data.Items.Select(p => p.Name));
        }

        [Fact]
        public async Task SearchAsync_WithCombinedFilters_ShouldReturnOnlyMatchingPets()
        {
            // Arrange
            using var database = new TestDatabaseHelper();
            await using var context = database.CreateContext();

            ApplicationUser owner = new ApplicationUser
            {
                Id = "filter-owner",
                UserName = "filterowner@test.com",
                Email = "filterowner@test.com"
            };

            context.Users.Add(owner);
            await context.SaveChangesAsync();

            DateTime createdOn = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            context.Pets.AddRange(
                new Pet
                {
                    Name = "Luna",
                    Species = "Cat",
                    Gender = PetGender.Female,
                    Status = PetStatus.Available,
                    Location = "Sofia",
                    Description = "Friendly cat",
                    OwnerId = owner.Id,
                    CreatedOn = createdOn
                },
                new Pet
                {
                    Name = "Max",
                    Species = "Cat",
                    Gender = PetGender.Male,
                    Status = PetStatus.Available,
                    Location = "Sofia",
                    Description = "Friendly cat",
                    OwnerId = owner.Id,
                    CreatedOn = createdOn
                },
                new Pet
                {
                    Name = "Mia",
                    Species = "Cat",
                    Gender = PetGender.Female,
                    Status = PetStatus.Adopted,
                    Location = "Sofia",
                    Description = "Friendly cat",
                    OwnerId = owner.Id,
                    CreatedOn = createdOn
                },
                new Pet
                {
                    Name = "Bella",
                    Species = "Cat",
                    Gender = PetGender.Female,
                    Status = PetStatus.Available,
                    Location = "Plovdiv",
                    Description = "Friendly cat",
                    OwnerId = owner.Id,
                    CreatedOn = createdOn
                },
                new Pet
                {
                    Name = "Roxy",
                    Species = "Dog",
                    Gender = PetGender.Female,
                    Status = PetStatus.Available,
                    Location = "Sofia",
                    Description = "Friendly dog",
                    OwnerId = owner.Id,
                    CreatedOn = createdOn
                });

            await context.SaveChangesAsync();

            PetService service = new PetService(context);

            PetSearchQueryDto query = new PetSearchQueryDto
            {
                SearchTerm = "Cat",
                Location = "Sofia",
                Gender = PetGender.Female,
                Status = PetStatus.Available
            };

            // Act
            ServiceResult<PagedResult<PetDto>> result = await service.SearchAsync(query);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);

            Assert.Single(result.Data.Items);
            Assert.Equal("Luna", result.Data.Items.Single().Name);
            Assert.Equal(1, result.Data.TotalCount);
        }

        [Fact]
        public async Task SearchAvailableAsync_ShouldReturnOnlyAvailablePets()
        {
            // Arrange
            using var database = new TestDatabaseHelper();
            await using var context = database.CreateContext();

            ApplicationUser owner = new ApplicationUser
            {
                Id = "public-search-owner",
                UserName = "publicsearch@test.com",
                Email = "publicsearch@test.com"
            };

            context.Users.Add(owner);
            await context.SaveChangesAsync();

            context.Pets.AddRange(
                new Pet
                {
                    Name = "Luna",
                    Species = "Cat",
                    Description = "Friendly cat",
                    Location = "Varna",
                    Gender = PetGender.Female,
                    Status = PetStatus.Available,
                    OwnerId = owner.Id,
                    CreatedOn = DateTime.UtcNow
                },
                new Pet
                {
                    Name = "Max",
                    Species = "Dog",
                    Description = "Friendly dog",
                    Location = "Sofia",
                    Gender = PetGender.Male,
                    Status = PetStatus.Adopted,
                    OwnerId = owner.Id,
                    CreatedOn = DateTime.UtcNow
                });

            await context.SaveChangesAsync();

            PetService service = new PetService(context);

            // Act
            var result = await service.SearchAvailableAsync(new PetSearchQueryDto());

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);

            Assert.Single(result.Data.Items);
            Assert.Equal("Luna", result.Data.Items.Single().Name);
            Assert.Equal(1, result.Data.TotalCount);
        }

        [Fact]
        public async Task SearchAvailableAsync_WhenAdoptedStatusRequested_ShouldIgnoreStatusFilter()
        {
            // Arrange
            using var database = new TestDatabaseHelper();
            await using var context = database.CreateContext();

            ApplicationUser owner = new ApplicationUser
            {
                Id = "status-override-owner",
                UserName = "statusoverride@test.com",
                Email = "statusoverride@test.com"
            };

            context.Users.Add(owner);
            await context.SaveChangesAsync();

            context.Pets.AddRange(
                new Pet
                {
                    Name = "Bella",
                    Species = "Cat",
                    Description = "Friendly cat",
                    Location = "Plovdiv",
                    Gender = PetGender.Female,
                    Status = PetStatus.Available,
                    OwnerId = owner.Id,
                    CreatedOn = DateTime.UtcNow
                },
                new Pet
                {
                    Name = "Rocky",
                    Species = "Dog",
                    Description = "Friendly dog",
                    Location = "Plovdiv",
                    Gender = PetGender.Male,
                    Status = PetStatus.Adopted,
                    OwnerId = owner.Id,
                    CreatedOn = DateTime.UtcNow
                });

            await context.SaveChangesAsync();

            PetService service = new PetService(context);

            PetSearchQueryDto query = new PetSearchQueryDto
            {
                Status = PetStatus.Adopted
            };

            // Act
            ServiceResult<PagedResult<PetDto>> result = await service.SearchAvailableAsync(query);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);

            Assert.Single(result.Data.Items);

            Assert.Equal(
                PetStatus.Available,
                result.Data.Items.Single().Status);

            Assert.Equal("Bella", result.Data.Items.Single().Name);
        }

        [Fact]
        public async Task DeleteAsync_WhenPetIsHidden_ShouldFailAndPreserveAdoptionHistory()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();
            await using ApplicationDbContext context = database.CreateContext();

            ApplicationUser owner = new()
            {
                Id = "hidden-delete-owner",
                UserName = "hidden-delete-owner@test.com",
                Email = "hidden-delete-owner@test.com"
            };

            ApplicationUser applicant = new()
            {
                Id = "hidden-delete-applicant",
                UserName = "hidden-delete-applicant@test.com",
                Email = "hidden-delete-applicant@test.com"
            };

            context.Users.AddRange(owner, applicant);

            Pet pet = new()
            {
                Name = "Luna",
                Species = "Cat",
                Description = "A listing hidden by an administrator.",
                Location = "Varna",
                Status = PetStatus.Hidden,
                OwnerId = owner.Id,
                CreatedOn = DateTime.UtcNow
            };

            context.Pets.Add(pet);
            await context.SaveChangesAsync();

            AdoptionRequest request = new()
            {
                PetId = pet.Id,
                ApplicantId = applicant.Id,
                Message = "I would love to adopt Luna.",
                Status = AdoptionRequestStatus.Rejected,
                CreatedOn = DateTime.UtcNow
            };

            context.AdoptionRequests.Add(request);
            await context.SaveChangesAsync();

            PetService service = new PetService(context);

            // Act
            ServiceResult result = await service.DeleteAsync(pet.Id, owner.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.PetNotAvailable, result.ErrorKey);

            await using ApplicationDbContext verificationContext = database.CreateContext();

            Pet? savedPet = await verificationContext.Pets.FindAsync(pet.Id);

            Assert.NotNull(savedPet);
            Assert.Equal(PetStatus.Hidden, savedPet.Status);

            AdoptionRequest? savedRequest = await verificationContext.AdoptionRequests.FindAsync(request.Id);

            Assert.NotNull(savedRequest);
            Assert.Equal(AdoptionRequestStatus.Rejected, savedRequest.Status);
        }

        [Fact]
        public async Task DeleteAsync_WithExistingFavorites_ShouldRemovePetAndFavorites()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser owner = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "owner@test.com",
                Email = "owner@test.com"
            };

            ApplicationUser user = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "user@test.com",
                Email = "user@test.com"
            };

            database.Context.Users.AddRange(owner, user);

            Pet pet = new Pet
            {
                Species = "Dog",
                Description = "A friendly dog.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            database.Context.PetFavorites.Add(new PetFavorite
            {
                UserId = user.Id,
                PetId = pet.Id
            });

            await database.Context.SaveChangesAsync();

            PetService service = new PetService(database.Context);

            // Act
            ServiceResult result = await service.DeleteAsync(pet.Id, owner.Id);

            // Assert
            Assert.True(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            Assert.False(await verificationContext.Pets.AnyAsync(p => p.Id == pet.Id));

            Assert.False(await verificationContext.PetFavorites.AnyAsync(f => f.PetId == pet.Id));
        }

        [Fact]
        public async Task DeleteAsync_WithAssociatedReports_ShouldRemovePetAndReports()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser owner = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "owner@test.com",
                Email = "owner@test.com"
            };

            ApplicationUser reporter = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "reporter@test.com",
                Email = "reporter@test.com"
            };

            database.Context.Users.AddRange(owner, reporter);

            Pet pet = new Pet
            {
                Name = "Buddy",
                Species = "Dog",
                Description = "A friendly dog looking for a home.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            PetReport report = new PetReport
            {
                PetId = pet.Id,
                ReporterId = reporter.Id,
                Reason = PetReportReason.SuspiciousListing,
                Description = "This listing needs review.",
                Status = PetReportStatus.Pending
            };

            database.Context.PetReports.Add(report);
            await database.Context.SaveChangesAsync();

            PetService service = new PetService(database.Context);

            // Act
            ServiceResult result = await service.DeleteAsync(pet.Id, owner.Id);

            // Assert
            Assert.True(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            Assert.False(await verificationContext.Pets.AnyAsync(p => p.Id == pet.Id));

            Assert.False(await verificationContext.PetReports.AnyAsync(r => r.PetId == pet.Id));
        }
    }
}