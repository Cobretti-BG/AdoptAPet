namespace AdoptAPet.Services.Core.Services
{
    using Microsoft.EntityFrameworkCore;

    using Data;
    using Data.Models;
    using Data.Models.Enums;

    using Common.Contracts;
    using Common.DTOs;
    using Common.Results;
    using Common.Errors;

    public class PetFavoriteService : IPetFavoriteService
    {
        private readonly ApplicationDbContext context;

        public PetFavoriteService(ApplicationDbContext context)
        {
            this.context = context;
        }

        public async Task<ServiceResult> AddFavoriteAsync(int petId, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return ServiceResult.Failure(ServiceErrorKeys.UserNotAuthenticated, ServiceErrorMessages.UserNotAuthenticated);
            }

            bool userExists = await context.Users
                .AnyAsync(u => u.Id == userId);

            if (!userExists)
            {
                return ServiceResult.Failure(ServiceErrorKeys.UserNotFound, ServiceErrorMessages.UserNotFound);
            }

            Pet? pet = await context.Pets
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == petId);

            if (pet == null)
            {
                return ServiceResult.Failure(ServiceErrorKeys.PetNotFound, ServiceErrorMessages.PetNotFound);
            }

            if (pet.Status != PetStatus.Available)
            {
                return ServiceResult.Failure(ServiceErrorKeys.PetNotAvailable, ServiceErrorMessages.PetNotAvailable);
            }

            bool alreadyFavorited = await context.PetFavorites
                .AnyAsync(f => f.UserId == userId && f.PetId == petId);

            if (alreadyFavorited)
            {
                return ServiceResult.Failure(ServiceErrorKeys.FavoriteAlreadyExists, ServiceErrorMessages.FavoriteAlreadyExists);
            }

            PetFavorite favorite = new PetFavorite
            {
                UserId = userId,
                PetId = petId,
                CreatedOn = DateTime.UtcNow
            };

            context.PetFavorites.Add(favorite);

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                context.Entry(favorite).State = EntityState.Detached;

                bool duplicateExists = await context.PetFavorites
                    .AsNoTracking()
                    .AnyAsync(f => f.UserId == userId && f.PetId == petId);

                if (duplicateExists)
                {
                    return ServiceResult.Failure(ServiceErrorKeys.FavoriteAlreadyExists, ServiceErrorMessages.FavoriteAlreadyExists);
                }

                throw;
            }

            return ServiceResult.Success();

        }

        public async Task<ServiceResult<IReadOnlyCollection<PetDto>>> GetUserFavoritesAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return ServiceResult<IReadOnlyCollection<PetDto>>.Failure(ServiceErrorKeys.UserNotAuthenticated, ServiceErrorMessages.UserNotAuthenticated);
            }

            bool userExists = await context.Users
                .AnyAsync(u => u.Id == userId);

            if (!userExists)
            {
                return ServiceResult<IReadOnlyCollection<PetDto>>.Failure(ServiceErrorKeys.UserNotFound, ServiceErrorMessages.UserNotFound);
            }

            List<PetDto> favorites = await context.PetFavorites
                .AsNoTracking()
                .Where(f => f.UserId == userId && f.Pet.Status == PetStatus.Available)
                .OrderByDescending(f => f.CreatedOn)
                .Select(f => new PetDto
                {
                    Id = f.Pet.Id,
                    Name = f.Pet.Name,
                    Species = f.Pet.Species,
                    Breed = f.Pet.Breed,
                    Gender = f.Pet.Gender,
                    DateOfBirth = f.Pet.DateOfBirth,
                    Color = f.Pet.Color,
                    Description = f.Pet.Description,
                    Location = f.Pet.Location,
                    ImageUrl = f.Pet.ImageUrl,
                    Status = f.Pet.Status,
                    CreatedOn = f.Pet.CreatedOn,
                    OwnerId = f.Pet.OwnerId
                })
                .ToListAsync();

            return ServiceResult<IReadOnlyCollection<PetDto>>.Success(favorites);
        }

        public async Task<ServiceResult> RemoveFavoriteAsync(int petId, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return ServiceResult.Failure(ServiceErrorKeys.UserNotAuthenticated, ServiceErrorMessages.UserNotAuthenticated);
            }

            bool userExists = await context.Users
                .AnyAsync(u => u.Id == userId);

            if (!userExists)
            {
                return ServiceResult.Failure(ServiceErrorKeys.UserNotFound, ServiceErrorMessages.UserNotFound);
            }

            PetFavorite? favorite = await context.PetFavorites
                .FirstOrDefaultAsync(f => f.PetId == petId && f.UserId == userId);

            if (favorite == null)
            {
                return ServiceResult.Failure(ServiceErrorKeys.FavoriteNotFound, ServiceErrorMessages.FavoriteNotFound);
            }

            context.PetFavorites.Remove(favorite);

            await context.SaveChangesAsync();

            return ServiceResult.Success();
        }

        public async Task<ServiceResult<bool>> IsFavoriteAsync(int petId, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return ServiceResult<bool>.Failure(ServiceErrorKeys.UserNotAuthenticated, ServiceErrorMessages.UserNotAuthenticated);
            }

            bool userExists = await context.Users
                .AnyAsync(u => u.Id == userId);

            if (!userExists)
            {
                return ServiceResult<bool>.Failure(ServiceErrorKeys.UserNotFound, ServiceErrorMessages.UserNotFound);
            }

            if (petId <= 0)
            {
                return ServiceResult<bool>.Failure(ServiceErrorKeys.PetNotFound, ServiceErrorMessages.PetNotFound);
            }

            bool petExists = await context.Pets
                .AnyAsync(p => p.Id == petId);

            if (!petExists)
            {
                return ServiceResult<bool>.Failure(ServiceErrorKeys.PetNotFound, ServiceErrorMessages.PetNotFound);
            }

            bool isFavorite = await context.PetFavorites
                .AsNoTracking()
                .AnyAsync(f => f.PetId == petId && f.UserId == userId);

            return ServiceResult<bool>.Success(isFavorite);
        }
    }
}