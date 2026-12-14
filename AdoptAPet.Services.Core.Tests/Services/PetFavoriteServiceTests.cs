namespace AdoptAPet.Services.Core.Tests.Services
{
    using AdoptAPet.Services.Common.DTOs;
    using AdoptAPet.Services.Common.Results;
    
    using Common.Errors;
    using Core.Services;
    
    using Data;
    using Data.Models;
    using Data.Models.Enums;
    
    using Helpers;
    using Microsoft.EntityFrameworkCore;
    
    using Xunit;

    public class PetFavoriteServiceTests
    {
        [Fact]
        public async Task AddFavoriteAsync_WithMissingUserId_ShouldReturnUserNotAuthenticated()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetFavoriteService service = new PetFavoriteService(database.Context);

            // Act
            ServiceResult result = await service.AddFavoriteAsync(petId: 1, userId: string.Empty);

            // Assert
            Assert.False(result.IsSuccess);

            Assert.Equal(ServiceErrorKeys.UserNotAuthenticated, result.ErrorKey);
        }

        [Fact]
        public async Task AddFavoriteAsync_WithValidData_ShouldSaveFavorite()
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
                Name = "Buddy",
                Species = "Dog",
                Description = "A friendly dog looking for a home.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id
            };

            database.Context.Pets.Add(pet);

            await database.Context.SaveChangesAsync();

            PetFavoriteService service = new PetFavoriteService(database.Context);

            // Act
            ServiceResult result = await service.AddFavoriteAsync(pet.Id, user.Id);

            // Assert
            Assert.True(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            PetFavorite? savedFavorite = await verificationContext.PetFavorites
                    .AsNoTracking()
                    .SingleOrDefaultAsync(f => f.UserId == user.Id && f.PetId == pet.Id);

            Assert.NotNull(savedFavorite);

            Assert.True(savedFavorite.Id > 0);
            Assert.Equal(user.Id, savedFavorite.UserId);
            Assert.Equal(pet.Id, savedFavorite.PetId);
            Assert.True(savedFavorite.CreatedOn <= DateTime.UtcNow);
        }

        [Fact]
        public async Task AddFavoriteAsync_WithNonexistentUser_ShouldReturnUserNotFound()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetFavoriteService service = new PetFavoriteService(database.Context);

            // Act
            var result = await service.AddFavoriteAsync(petId: 1, userId: Guid.NewGuid().ToString());

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.UserNotFound, result.ErrorKey);
        }

        [Fact]
        public async Task AddFavoriteAsync_WithNonexistentPet_ShouldReturnPetNotFound()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser user = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "user@test.com",
                Email = "user@test.com"
            };

            database.Context.Users.Add(user);
            await database.Context.SaveChangesAsync();

            PetFavoriteService service = new PetFavoriteService(database.Context);

            // Act
            ServiceResult result = await service.AddFavoriteAsync(petId: 99999, userId: user.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.PetNotFound, result.ErrorKey);
        }

        [Theory]
        [InlineData(PetStatus.Adopted)]
        [InlineData(PetStatus.Hidden)]
        public async Task AddFavoriteAsync_WithUnavailablePet_ShouldReturnPetNotAvailable(PetStatus status)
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
                Status = status,
                OwnerId = owner.Id
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            PetFavoriteService service = new PetFavoriteService(database.Context);

            // Act
            ServiceResult result = await service.AddFavoriteAsync(pet.Id, user.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.PetNotAvailable, result.ErrorKey);

            Assert.False(await database.Context.PetFavorites.AnyAsync(f => f.UserId == user.Id && f.PetId == pet.Id));
        }

        [Fact]
        public async Task AddFavoriteAsync_WithDuplicateFavorite_ShouldReturnFavoriteAlreadyExists()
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
                Species = "Cat",
                Description = "A friendly cat.",
                Location = "Plovdiv",
                Status = PetStatus.Available,
                OwnerId = owner.Id
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            PetFavoriteService service = new PetFavoriteService(database.Context);

            // Act
            ServiceResult firstResult = await service.AddFavoriteAsync(pet.Id, user.Id);
            ServiceResult secondResult = await service.AddFavoriteAsync(pet.Id, user.Id);

            // Assert
            Assert.True(firstResult.IsSuccess);

            Assert.False(secondResult.IsSuccess);
            Assert.Equal(ServiceErrorKeys.FavoriteAlreadyExists, secondResult.ErrorKey);

            Assert.Equal(1, await database.Context.PetFavorites.CountAsync(f => f.UserId == user.Id && f.PetId == pet.Id));
        }

        [Fact]
        public async Task RemoveFavoriteAsync_WithMissingUserId_ShouldReturnUserNotAuthenticated()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetFavoriteService service = new PetFavoriteService(database.Context);

            // Act
            ServiceResult result = await service.RemoveFavoriteAsync(1, string.Empty);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.UserNotAuthenticated, result.ErrorKey);
        }

        [Fact]
        public async Task RemoveFavoriteAsync_WithNonexistentUser_ShouldReturnUserNotFound()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetFavoriteService service = new PetFavoriteService(database.Context);

            // Act
            ServiceResult result = await service.RemoveFavoriteAsync(1, Guid.NewGuid().ToString());

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.UserNotFound, result.ErrorKey);
        }

        [Fact]
        public async Task RemoveFavoriteAsync_WithNonexistentFavorite_ShouldReturnFavoriteNotFound()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser user = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "user@test.com",
                Email = "user@test.com"
            };

            database.Context.Users.Add(user);
            await database.Context.SaveChangesAsync();

            PetFavoriteService service = new PetFavoriteService(database.Context);

            // Act
            ServiceResult result = await service.RemoveFavoriteAsync(9999, user.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.FavoriteNotFound, result.ErrorKey);
        }

        [Fact]
        public async Task RemoveFavoriteAsync_WithValidFavorite_ShouldDeleteFavorite()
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

            PetFavoriteService service = new PetFavoriteService(database.Context);

            // Act
            ServiceResult result = await service.RemoveFavoriteAsync(pet.Id, user.Id);

            // Assert
            Assert.True(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            Assert.False(await verificationContext.PetFavorites.AnyAsync(f => f.UserId == user.Id && f.PetId == pet.Id));
        }

        [Fact]
        public async Task RemoveFavoriteAsync_WithAnotherUsersFavorite_ShouldReturnFavoriteNotFound()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser owner = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "owner@test.com",
                Email = "owner@test.com"
            };

            ApplicationUser firstUser = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "first@test.com",
                Email = "first@test.com"
            };

            ApplicationUser secondUser = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "second@test.com",
                Email = "second@test.com"
            };

            database.Context.Users.AddRange(owner, firstUser, secondUser);

            Pet pet = new Pet
            {
                Species = "Cat",
                Description = "A friendly cat.",
                Location = "Plovdiv",
                Status = PetStatus.Available,
                OwnerId = owner.Id
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            database.Context.PetFavorites.Add(new PetFavorite
            {
                UserId = firstUser.Id,
                PetId = pet.Id
            });

            await database.Context.SaveChangesAsync();

            PetFavoriteService service = new PetFavoriteService(database.Context);

            // Act: second user attempts to remove the first user's favorite.
            ServiceResult result = await service.RemoveFavoriteAsync(pet.Id, secondUser.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.FavoriteNotFound, result.ErrorKey);

            using ApplicationDbContext verificationContext = database.CreateContext();

            Assert.True(await verificationContext.PetFavorites.AnyAsync(f => f.UserId == firstUser.Id && f.PetId == pet.Id));
        }

        [Fact]
        public async Task GetUserFavoritesAsync_WithMissingUserId_ShouldReturnUserNotAuthenticated()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetFavoriteService service =
                new PetFavoriteService(database.Context);

            // Act
            var result = await service.GetUserFavoritesAsync(string.Empty);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(
                ServiceErrorKeys.UserNotAuthenticated,
                result.ErrorKey);
        }

        [Fact]
        public async Task GetUserFavoritesAsync_WithNonexistentUser_ShouldReturnUserNotFound()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetFavoriteService service =
                new PetFavoriteService(database.Context);

            // Act
            var result = await service.GetUserFavoritesAsync(
                Guid.NewGuid().ToString());

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(
                ServiceErrorKeys.UserNotFound,
                result.ErrorKey);
        }

        [Fact]
        public async Task GetUserFavoritesAsync_WithNoFavorites_ShouldReturnEmptyCollection()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser user = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "user@test.com",
                Email = "user@test.com"
            };

            database.Context.Users.Add(user);
            await database.Context.SaveChangesAsync();

            PetFavoriteService service =
                new PetFavoriteService(database.Context);

            // Act
            var result = await service.GetUserFavoritesAsync(user.Id);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);
            Assert.Empty(result.Data);
        }

        [Fact]
        public async Task GetUserFavoritesAsync_ShouldReturnOnlyCurrentUsersFavorites()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser owner = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "owner@test.com",
                Email = "owner@test.com"
            };

            ApplicationUser firstUser = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "first@test.com",
                Email = "first@test.com"
            };

            ApplicationUser secondUser = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "second@test.com",
                Email = "second@test.com"
            };

            database.Context.Users.AddRange(owner, firstUser, secondUser);

            Pet firstPet = new Pet
            {
                Name = "Buddy",
                Species = "Dog",
                Description = "A friendly dog.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id
            };

            Pet secondPet = new Pet
            {
                Name = "Milo",
                Species = "Cat",
                Description = "A friendly cat.",
                Location = "Plovdiv",
                Status = PetStatus.Available,
                OwnerId = owner.Id
            };

            database.Context.Pets.AddRange(firstPet, secondPet);
            await database.Context.SaveChangesAsync();

            database.Context.PetFavorites.AddRange(
                new PetFavorite
                {
                    UserId = firstUser.Id,
                    PetId = firstPet.Id
                },
                new PetFavorite
                {
                    UserId = secondUser.Id,
                    PetId = secondPet.Id
                });

            await database.Context.SaveChangesAsync();

            PetFavoriteService service =
                new PetFavoriteService(database.Context);

            // Act
            var result = await service.GetUserFavoritesAsync(firstUser.Id);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);

            var favorite = Assert.Single(result.Data);

            Assert.Equal(firstPet.Id, favorite.Id);
            Assert.Equal("Buddy", favorite.Name);
        }

        [Fact]
        public async Task GetUserFavoritesAsync_ShouldExcludeAdoptedAndHiddenPets()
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

            Pet availablePet = new Pet
            {
                Name = "Buddy",
                Species = "Dog",
                Description = "Available for adoption.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id
            };

            Pet adoptedPet = new Pet
            {
                Name = "Milo",
                Species = "Cat",
                Description = "Already adopted.",
                Location = "Plovdiv",
                Status = PetStatus.Adopted,
                OwnerId = owner.Id
            };

            Pet hiddenPet = new Pet
            {
                Name = "Coco",
                Species = "Parrot",
                Description = "Listing is hidden.",
                Location = "Varna",
                Status = PetStatus.Hidden,
                OwnerId = owner.Id
            };

            database.Context.Pets.AddRange(availablePet, adoptedPet, hiddenPet);

            await database.Context.SaveChangesAsync();

            database.Context.PetFavorites.AddRange(
                new PetFavorite
                {
                    UserId = user.Id,
                    PetId = availablePet.Id
                },
                new PetFavorite
                {
                    UserId = user.Id,
                    PetId = adoptedPet.Id
                },
                new PetFavorite
                {
                    UserId = user.Id,
                    PetId = hiddenPet.Id
                });

            await database.Context.SaveChangesAsync();

            PetFavoriteService service = new PetFavoriteService(database.Context);

            // Act
            ServiceResult<IReadOnlyCollection<PetDto>> result = await service.GetUserFavoritesAsync(user.Id);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);

            PetDto favorite = Assert.Single(result.Data);

            Assert.Equal(availablePet.Id, favorite.Id);
            Assert.Equal("Buddy", favorite.Name);

            // Unavailable favorites remain in the database.
            Assert.Equal(3, await database.Context.PetFavorites .CountAsync(f => f.UserId == user.Id));
        }

        [Theory]
        [InlineData(PetStatus.Adopted)]
        [InlineData(PetStatus.Hidden)]
        public async Task RemoveFavoriteAsync_WithUnavailablePet_ShouldRemoveFavorite(PetStatus status)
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
                Status = status,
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

            PetFavoriteService service = new PetFavoriteService(database.Context);

            // Act
            ServiceResult result = await service.RemoveFavoriteAsync(pet.Id, user.Id);

            // Assert
            Assert.True(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            Assert.False(await verificationContext.PetFavorites.AnyAsync(f =>f.UserId == user.Id && f.PetId == pet.Id));
        }

        [Fact]
        public async Task PetFavorites_WithDuplicateAcrossContexts_ShouldRejectSecondInsert()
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

            using ApplicationDbContext firstContext = database.CreateContext();

            using ApplicationDbContext secondContext = database.CreateContext();

            // Act: first database context saves the favorite.
            firstContext.PetFavorites.Add(new PetFavorite
            {
                UserId = user.Id,
                PetId = pet.Id
            });

            await firstContext.SaveChangesAsync();

            // A second context attempts to insert the same favorite.
            secondContext.PetFavorites.Add(new PetFavorite
            {
                UserId = user.Id,
                PetId = pet.Id
            });

            // Assert: database rejects the duplicate.
            await Assert.ThrowsAsync<DbUpdateException>(
                () => secondContext.SaveChangesAsync());

            using ApplicationDbContext verificationContext = database.CreateContext();

            int favoriteCount = await verificationContext.PetFavorites
                .CountAsync(f => f.UserId == user.Id && f.PetId == pet.Id);

            Assert.Equal(1, favoriteCount);
        }
    }
}