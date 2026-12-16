namespace AdoptAPet.Services.Core.Services
{
    using Microsoft.EntityFrameworkCore;

    using Data;
    using Data.Models;
    using Data.Models.Enums;

    using Common.Contracts;
    using Common.DTOs;
    using Common.Errors;
    using Common.Results;

    public class PetReportService : IPetReportService
    {
        private readonly ApplicationDbContext context;
        private readonly IPetModerationService petModerationService;

        public PetReportService(ApplicationDbContext context, IPetModerationService petModerationService)
        {
            this.context = context;
            this.petModerationService = petModerationService;
        }

        public async Task<ServiceResult<int>> CreateAsync(CreatePetReportDto dto, string reporterId)
        {
            if (dto == null)
            {
                return ServiceResult<int>.Failure(ServiceErrorKeys.ValidationFailed, "Report information is required.");
            }

            if (dto.PetId <= 0)
            {
                return ServiceResult<int>.Failure(ServiceErrorKeys.PetNotFound, ServiceErrorMessages.PetNotFound);
            }

            if (!Enum.IsDefined(dto.Reason))
            {
                return ServiceResult<int>.Failure(ServiceErrorKeys.ValidationFailed, "Please select a valid report reason.");
            }

            string? description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

            if (description?.Length > 1000)
            {
                return ServiceResult<int>.Failure(ServiceErrorKeys.ValidationFailed, "The report description cannot exceed 1000 characters.");
            }

            if (string.IsNullOrWhiteSpace(reporterId))
            {
                return ServiceResult<int>.Failure(ServiceErrorKeys.UserNotAuthenticated, ServiceErrorMessages.UserNotAuthenticated);
            }

            bool reporterExists = await context.Users
                .AnyAsync(u => u.Id == reporterId);

            if (!reporterExists)
            {
                return ServiceResult<int>.Failure(ServiceErrorKeys.UserNotFound, ServiceErrorMessages.UserNotFound);
            }

            Pet? pet = await context.Pets
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == dto.PetId);

            if (pet == null)
            {
                return ServiceResult<int>.Failure(ServiceErrorKeys.PetNotFound, ServiceErrorMessages.PetNotFound);
            }

            if (pet.Status != PetStatus.Available)
            {
                return ServiceResult<int>.Failure(ServiceErrorKeys.PetNotAvailable, ServiceErrorMessages.PetNotAvailable);
            }

            if (pet.OwnerId == reporterId)
            {
                return ServiceResult<int>.Failure(ServiceErrorKeys.CannotReportOwnPet, ServiceErrorMessages.CannotReportOwnPet);
            }

            bool alreadyPending = await context.PetReports
                .AnyAsync(r =>
                    r.PetId == dto.PetId &&
                    r.ReporterId == reporterId &&
                    r.Status == PetReportStatus.Pending);

            if (alreadyPending)
            {
                return ServiceResult<int>.Failure(ServiceErrorKeys.ReportAlreadyPending, ServiceErrorMessages.ReportAlreadyPending);
            }

            PetReport report = new PetReport
            {
                PetId = dto.PetId,
                ReporterId = reporterId,
                Reason = dto.Reason,
                Description = description,
                Status = PetReportStatus.Pending,
                CreatedOn = DateTime.UtcNow
            };

            context.PetReports.Add(report);

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                context.Entry(report).State = EntityState.Detached;

                bool pendingReportExists = await context.PetReports
                    .AsNoTracking()
                    .AnyAsync(r =>
                        r.PetId == dto.PetId &&
                        r.ReporterId == reporterId &&
                        r.Status == PetReportStatus.Pending);

                if (pendingReportExists)
                {
                    return ServiceResult<int>.Failure(ServiceErrorKeys.ReportAlreadyPending, ServiceErrorMessages.ReportAlreadyPending);
                }

                throw;
            }

            return ServiceResult<int>.Success(report.Id);
        }

        public async Task<ServiceResult<IReadOnlyCollection<PetReportDto>>>GetPendingAsync()
        {
            List<PetReportDto> reports = await context.PetReports
                .AsNoTracking()
                .Where(r => r.Status == PetReportStatus.Pending)
                .OrderByDescending(r => r.CreatedOn)
                .ThenByDescending(r => r.Id)
                .Select(r => new PetReportDto
                {
                    Id = r.Id,
                    PetId = r.PetId,
                    PetName = r.Pet.Name ?? r.Pet.Species,
                    ReporterId = r.ReporterId,
                    Reason = r.Reason,
                    Description = r.Description,
                    Status = r.Status,
                    CreatedOn = r.CreatedOn,
                    ReviewedOn = r.ReviewedOn
                })
                .ToListAsync();

            return ServiceResult<IReadOnlyCollection<PetReportDto>>.Success(reports);
        }

        public async Task<ServiceResult> DismissAsync(int reportId)
        {
            if (reportId <= 0)
            {
                return ServiceResult.Failure(ServiceErrorKeys.ReportNotFound, ServiceErrorMessages.ReportNotFound);
            }

            PetReport? report = await context.PetReports
                .FirstOrDefaultAsync(r => r.Id == reportId);

            if (report == null)
            {
                return ServiceResult.Failure(ServiceErrorKeys.ReportNotFound, ServiceErrorMessages.ReportNotFound);
            }

            if (report.Status != PetReportStatus.Pending)
            {
                return ServiceResult.Failure(ServiceErrorKeys.ReportAlreadyReviewed, ServiceErrorMessages.ReportAlreadyReviewed);
            }

            report.Status = PetReportStatus.Dismissed;
            report.ReviewedOn = DateTime.UtcNow;

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return ServiceResult.Failure(ServiceErrorKeys.ConcurrencyConflict, ServiceErrorMessages.ConcurrencyConflict);
            }

            return ServiceResult.Success();
        }

        public async Task<ServiceResult> ResolveAsync(int reportId)
        {
            if (reportId <= 0)
            {
                return ServiceResult.Failure(ServiceErrorKeys.ReportNotFound, ServiceErrorMessages.ReportNotFound);
            }

            PetReport? report = await context.PetReports
                .FirstOrDefaultAsync(r => r.Id == reportId);

            if (report == null)
            {
                return ServiceResult.Failure(ServiceErrorKeys.ReportNotFound, ServiceErrorMessages.ReportNotFound);
            }

            if (report.Status != PetReportStatus.Pending)
            {
                return ServiceResult.Failure(ServiceErrorKeys.ReportAlreadyReviewed, ServiceErrorMessages.ReportAlreadyReviewed);
            }

            await using var transaction = await context.Database.BeginTransactionAsync();

            try
            {
                ServiceResult hideResult = await petModerationService.HideAsync(report.PetId);

                if (!hideResult.IsSuccess)
                {
                    await transaction.RollbackAsync();

                    context.ChangeTracker.Clear();

                    return hideResult;
                }

                await transaction.CommitAsync();

                return ServiceResult.Success();
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync();
                context.ChangeTracker.Clear();

                return ServiceResult.Failure(ServiceErrorKeys.ConcurrencyConflict, ServiceErrorMessages.ConcurrencyConflict);
            }
            catch
            {
                await transaction.RollbackAsync();
                context.ChangeTracker.Clear();

                throw;
            }
        }

    }
}
