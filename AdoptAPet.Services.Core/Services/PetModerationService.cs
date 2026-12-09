
namespace AdoptAPet.Services.Core.Services
{
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Storage;

    using Data;
    using Data.Models;
    using Data.Models.Enums;

    using Common.Contracts;
    using Common.Errors;
    using Common.Results;
    public class PetModerationService : IPetModerationService
    {
        private readonly ApplicationDbContext context;

        public PetModerationService(ApplicationDbContext context)
        {
            this.context = context;
        }

        public async Task<ServiceResult> HideAsync(int petId)
        {
            Pet? pet = await context.Pets
                .FirstOrDefaultAsync(p => p.Id == petId);

            if (pet == null)
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.PetNotFound,
                    ServiceErrorMessages.PetNotFound);
            }

            if (pet.Status == PetStatus.Hidden)
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.PetAlreadyHidden,
                    ServiceErrorMessages.PetAlreadyHidden);
            }

            if (pet.Status != PetStatus.Available)
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.PetCannotBeHidden,
                    ServiceErrorMessages.PetCannotBeHidden);
            }

            // Update the pet and its pending adoption requests together.
            await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync();

            pet.Status = PetStatus.Hidden;

            List<AdoptionRequest> pendingRequests = await context.AdoptionRequests
                    .Where(request =>
                        request.PetId == petId &&
                        request.Status == AdoptionRequestStatus.Pending)
                    .ToListAsync();

            foreach (AdoptionRequest request in pendingRequests)
            {
                request.Status = AdoptionRequestStatus.Rejected;
            }


            try
            {
                await context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync();

                return ServiceResult.Failure(ServiceErrorKeys.ConcurrencyConflict, ServiceErrorMessages.ConcurrencyConflict);
            }

            return ServiceResult.Success();
        }

        public async Task<ServiceResult> RestoreAsync(int petId)
        {
            Pet? pet = await context.Pets
                .FirstOrDefaultAsync(p => p.Id == petId);

            if (pet == null)
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.PetNotFound,
                    ServiceErrorMessages.PetNotFound);
            }

            if (pet.Status != PetStatus.Hidden)
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.PetNotHidden,
                    ServiceErrorMessages.PetNotHidden);
            }

            pet.Status = PetStatus.Available;

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return ServiceResult.Failure(
                    ServiceErrorKeys.ConcurrencyConflict,
                    ServiceErrorMessages.ConcurrencyConflict);
            }

            return ServiceResult.Success();
        }
    }
}