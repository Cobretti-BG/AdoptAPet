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

    using Validators;

    public class PetService : IPetService
    {
        private readonly ApplicationDbContext context;
        public PetService(ApplicationDbContext context)
        {
            this.context = context;
        }

        public async Task<ServiceResult<PetDto>> GetByIdAsync(int id)
        {
            if (id <= 0)
            {
                return ServiceResult<PetDto>.Failure(
                    ServiceErrorKeys.PetNotFound,
                    ServiceErrorMessages.PetNotFound);
            }
            Pet? pet = await context.Pets
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pet == null)
            {
                return ServiceResult<PetDto>.Failure(
                    ServiceErrorKeys.PetNotFound,
                    ServiceErrorMessages.PetNotFound);
            }

            return ServiceResult<PetDto>.Success(MapToDto(pet));
        }

        public async Task<ServiceResult<IReadOnlyCollection<PetDto>>> GetAvailableAsync()
        {
            IReadOnlyCollection<Pet> pets = await context.Pets
                .AsNoTracking()
                .Where(p => p.Status == PetStatus.Available)
                .OrderByDescending(p => p.CreatedOn)
                .ToListAsync();

            List<PetDto> petDtos = pets.Select(MapToDto).ToList();

            return ServiceResult<IReadOnlyCollection<PetDto>>
                .Success(petDtos);
        }

        public async Task<ServiceResult<IReadOnlyCollection<PetDto>>> GetAllAsync()
        {
            IReadOnlyCollection<Pet> pets = await context.Pets
                .AsNoTracking()
                .OrderByDescending(p => p.CreatedOn)
                .ToListAsync();

            IReadOnlyCollection<PetDto> petDtos = pets
                .Select(MapToDto)
                .ToList();

            return ServiceResult<IReadOnlyCollection<PetDto>>
                .Success(petDtos);
        }

        public Task<ServiceResult<PagedResult<PetDto>>> SearchAsync(PetSearchQueryDto query)
        {
            return SearchInternalAsync(query, availableOnly: false);
        }

        public Task<ServiceResult<PagedResult<PetDto>>> SearchAvailableAsync(
            PetSearchQueryDto query)
        {
            return SearchInternalAsync(query, availableOnly: true);
        }

        private async Task<ServiceResult<PagedResult<PetDto>>> SearchInternalAsync(PetSearchQueryDto query, bool availableOnly)
        {
            query ??= new PetSearchQueryDto();

            int pageSize = Math.Clamp(query.PageSize, 1, 50);
            int pageNumber = Math.Max(query.PageNumber, 1);

            IQueryable<Pet> petsQuery = context.Pets
                .AsNoTracking();

            if (availableOnly)
            {
                petsQuery = petsQuery.Where(p => p.Status == PetStatus.Available);
            }

            // Search by name, species or breed.
            if (!string.IsNullOrWhiteSpace(query.SearchTerm))
            {
                string searchTerm = query.SearchTerm.Trim();

                petsQuery = petsQuery.Where(p =>
                    (p.Name != null && p.Name.Contains(searchTerm)) ||
                    p.Species.Contains(searchTerm) ||
                    (p.Breed != null && p.Breed.Contains(searchTerm)));
            }

            // Filter by location.
            if (!string.IsNullOrWhiteSpace(query.Location))
            {
                string location = query.Location.Trim();

                petsQuery = petsQuery.Where(p => p.Location.Contains(location));
            }

            // Filter by gender.
            if (query.Gender.HasValue)
            {
                petsQuery = petsQuery.Where(p => p.Gender == query.Gender.Value);
            }

            // Filter by adoption status.
            if (!availableOnly && query.Status.HasValue)
            {
                petsQuery = petsQuery.Where(p => p.Status == query.Status.Value);
            }

            // Count matches before applying pagination.
            int totalCount = await petsQuery.CountAsync();

            int totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

            // Keep the requested page within the available range.
            pageNumber = Math.Min(pageNumber, Math.Max(totalPages, 1));

            List<Pet> pets = await petsQuery
                .OrderByDescending(p => p.CreatedOn)
                .ThenByDescending(p => p.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            PagedResult<PetDto> pagedResult = new PagedResult<PetDto>
            {
                Items = pets.Select(MapToDto).ToList(),
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            return ServiceResult<PagedResult<PetDto>>
                .Success(pagedResult);
        }

        public async Task<ServiceResult<IReadOnlyCollection<PetDto>>> GetByOwnerAsync(string ownerId)
        {

            if (string.IsNullOrWhiteSpace(ownerId))
            {
                return ServiceResult<IReadOnlyCollection<PetDto>>.Failure(
                    ServiceErrorKeys.UserNotAuthenticated,
                    ServiceErrorMessages.UserNotAuthenticated);
            }

            IEnumerable<Pet> pets = await context.Pets
                .AsNoTracking()
                .Where(p => p.OwnerId == ownerId)
                .OrderByDescending(p => p.CreatedOn)
                .ToListAsync();

            IReadOnlyCollection<PetDto> petDtos = pets.Select(MapToDto).ToList();

            return ServiceResult<IReadOnlyCollection<PetDto>>
                .Success(petDtos);
        }

        public async Task<ServiceResult<int>> CreateAsync(CreatePetDto dto, string ownerId)
        {
            if (dto == null)
            {
                return ServiceResult<int>.Failure(
                    ServiceErrorKeys.ValidationFailed,
                    ServiceErrorMessages.PetInformationRequired);
            }

            string? validationErrorCheck = PetInputValidator.Validate(dto);

            if (validationErrorCheck != null)
            {
                return ServiceResult<int>.Failure(
                    ServiceErrorKeys.ValidationFailed,
                    validationErrorCheck);
            }

            if (string.IsNullOrWhiteSpace(ownerId))
            {
                return ServiceResult<int>.Failure(
                    ServiceErrorKeys.UserNotAuthenticated,
                    ServiceErrorMessages.UserNotAuthenticated);
            }

            bool ownerExists = await context.Users
                .AnyAsync(u => u.Id == ownerId);

            if (!ownerExists)
            {
                return ServiceResult<int>.Failure(
                    ServiceErrorKeys.UserNotFound,
                    ServiceErrorMessages.UserNotFound);
            }

            Pet pet = new Pet
            {
                Name = NormalizeOptionalText(dto.Name),
                Species = dto.Species.Trim(),
                Breed = NormalizeOptionalText(dto.Breed),
                Gender = dto.Gender,
                DateOfBirth = dto.DateOfBirth,
                Color = NormalizeOptionalText(dto.Color),
                Description = dto.Description.Trim(),
                Location = dto.Location.Trim(),
                ImageUrl = NormalizeOptionalText(dto.ImageUrl),
                Status = PetStatus.Available,
                CreatedOn = DateTime.UtcNow,
                OwnerId = ownerId
            };

            context.Pets.Add(pet);

            await context.SaveChangesAsync();

            return ServiceResult<int>.Success(pet.Id);
        }

        public async Task<ServiceResult> UpdateAsync(int id, UpdatePetDto dto, string currentUserId)
        {
            if (id <= 0)
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.PetNotFound,
                    ServiceErrorMessages.PetNotFound);
            }
            if (dto == null)
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.ValidationFailed,
                    ServiceErrorMessages.PetInformationRequired);
            }

            string? validationErrorCheck = PetInputValidator.Validate(dto);

            if (validationErrorCheck != null)
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.ValidationFailed,
                    validationErrorCheck);
            }

            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.UserNotAuthenticated,
                    ServiceErrorMessages.UserNotAuthenticated);
            }

            Pet? pet = await context.Pets
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pet == null)
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.PetNotFound,
                    ServiceErrorMessages.PetNotFound);
            }

            if (pet.OwnerId != currentUserId)
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.Unauthorized,
                    ServiceErrorMessages.Unauthorized);
            }

            if (pet.Status != PetStatus.Available)
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.PetNotAvailable,
                    ServiceErrorMessages.PetCannotBeUpdated);
            }

            pet.Name = NormalizeOptionalText(dto.Name);
            pet.Species = dto.Species.Trim();
            pet.Breed = NormalizeOptionalText(dto.Breed);
            pet.Gender = dto.Gender;
            pet.DateOfBirth = dto.DateOfBirth;
            pet.Color = NormalizeOptionalText(dto.Color);
            pet.Description = dto.Description.Trim();
            pet.Location = dto.Location.Trim();
            pet.ImageUrl = NormalizeOptionalText(dto.ImageUrl);

            await context.SaveChangesAsync();

            return ServiceResult.Success();
        }

        public async Task<ServiceResult> DeleteAsync(int id, string currentUserId)
        {
            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.UserNotAuthenticated,
                    ServiceErrorMessages.UserNotAuthenticated);
            }

            Pet? pet = await context.Pets
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pet == null)
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.PetNotFound,
                    ServiceErrorMessages.PetNotFound);
            }

            if (pet.OwnerId != currentUserId)
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.Unauthorized,
                    ServiceErrorMessages.Unauthorized);
            }

            if (pet.Status == PetStatus.Hidden)
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.PetNotAvailable,
                    ServiceErrorMessages.HiddenPetCannotBeDeleted);
            }

            bool hasPendingRequests = await context.AdoptionRequests
                .AnyAsync(request =>
                    request.PetId == id &&
                    request.Status == AdoptionRequestStatus.Pending);

            if (hasPendingRequests)
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.PetHasAdoptionRequests,
                    ServiceErrorMessages.PetHasAdoptionRequests);
            }

            List<AdoptionRequest> requests = await context.AdoptionRequests
                .Where(request => request.PetId == id)
                .ToListAsync();

            List<PetFavorite> favorites = await context.PetFavorites
                .Where(favorite => favorite.PetId == id)
                .ToListAsync();

            List<PetReport> reports = await context.PetReports
                .Where(r => r.PetId == id)
                .ToListAsync();

            context.PetFavorites.RemoveRange(favorites);
            context.AdoptionRequests.RemoveRange(requests);
            context.PetReports.RemoveRange(reports);
            context.Pets.Remove(pet);

            await context.SaveChangesAsync();

            return ServiceResult.Success();
        }

        private static PetDto MapToDto(Pet pet)
        {
            return new PetDto
            {
                Id = pet.Id,
                Name = pet.Name,
                Species = pet.Species,
                Breed = pet.Breed,
                Gender = pet.Gender,
                DateOfBirth = pet.DateOfBirth,
                Color = pet.Color,
                Description = pet.Description,
                Location = pet.Location,
                ImageUrl = pet.ImageUrl,
                Status = pet.Status,
                CreatedOn = pet.CreatedOn,
                OwnerId = pet.OwnerId
            };
        }
        private static string? NormalizeOptionalText(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();
        }
    }
}