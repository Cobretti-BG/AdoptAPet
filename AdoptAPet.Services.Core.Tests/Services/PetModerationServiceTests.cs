namespace AdoptAPet.Services.Core.Tests.Services
{
    using Microsoft.EntityFrameworkCore;

    using Data;
    using Data.Models;
    using Data.Models.Enums;

    using Core.Services;
    using Core.Tests.Helpers;

    using Common.Errors;
    using Common.Results;

    public class PetModerationServiceTests
    {
        [Fact]
        public async Task HideAsync_WhenPetHasPendingRequests_ShouldHidePetAndRejectPendingRequests()
        {
            // Arrange
            using var database = new TestDatabaseHelper();
            await using var context = database.CreateContext();

            ApplicationUser owner = new ApplicationUser
            {
                Id = "moderation-owner",
                UserName = "moderation-owner@test.com",
                Email = "moderation-owner@test.com"
            };

            ApplicationUser applicant = new ApplicationUser
            {
                Id = "moderation-applicant",
                UserName = "moderation-applicant@test.com",
                Email = "moderation-applicant@test.com"
            };

            context.Users.AddRange(owner, applicant);
            await context.SaveChangesAsync();

            Pet pet = new Pet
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

            AdoptionRequest pendingRequest = new AdoptionRequest
            {
                PetId = pet.Id,
                ApplicantId = applicant.Id,
                Message = "I would love to adopt Luna.",
                Status = AdoptionRequestStatus.Pending,
                CreatedOn = DateTime.UtcNow
            };

            AdoptionRequest rejectedRequest = new AdoptionRequest
            {
                PetId = pet.Id,
                ApplicantId = applicant.Id,
                Message = "An earlier adoption request.",
                Status = AdoptionRequestStatus.Rejected,
                CreatedOn = DateTime.UtcNow.AddDays(-1)
            };

            context.AdoptionRequests.AddRange(pendingRequest, rejectedRequest);

            await context.SaveChangesAsync();

            PetModerationService service = new PetModerationService(context);

            // Act
            ServiceResult result = await service.HideAsync(pet.Id);

            // Assert
            Assert.True(result.IsSuccess);

            // Verify persisted database state with a fresh DbContext.
            await using var verificationContext = database.CreateContext();

            Pet? savedPet = await verificationContext.Pets
                .FindAsync(pet.Id);

            Assert.NotNull(savedPet);
            Assert.Equal(PetStatus.Hidden, savedPet.Status);

            AdoptionRequest? savedPendingRequest = await verificationContext.AdoptionRequests
                    .FindAsync(pendingRequest.Id);

            Assert.NotNull(savedPendingRequest);
            Assert.Equal(AdoptionRequestStatus.Rejected, savedPendingRequest.Status);

            AdoptionRequest? savedRejectedRequest = await verificationContext.AdoptionRequests
                    .FindAsync(rejectedRequest.Id);

            Assert.NotNull(savedRejectedRequest);
            Assert.Equal(AdoptionRequestStatus.Rejected, savedRejectedRequest.Status);
        }

        [Fact]
        public async Task RestoreAsync_WhenPetIsHidden_ShouldRestorePetWithoutReactivatingRequests()
        {
            // Arrange
            using var database = new TestDatabaseHelper();
            await using var context = database.CreateContext();

            ApplicationUser owner = new ApplicationUser
            {
                Id = "restore-owner",
                UserName = "restore-owner@test.com",
                Email = "restore-owner@test.com"
            };

            ApplicationUser applicant = new ApplicationUser
            {
                Id = "restore-applicant",
                UserName = "restore-applicant@test.com",
                Email = "restore-applicant@test.com"
            };

            context.Users.AddRange(owner, applicant);
            await context.SaveChangesAsync();

            Pet pet = new Pet
            {
                Name = "Bella",
                Species = "Dog",
                Description = "A friendly dog.",
                Location = "Sofia",
                OwnerId = owner.Id,
                Status = PetStatus.Hidden,
                CreatedOn = DateTime.UtcNow
            };

            context.Pets.Add(pet);
            await context.SaveChangesAsync();

            AdoptionRequest rejectedRequest = new AdoptionRequest
            {
                PetId = pet.Id,
                ApplicantId = applicant.Id,
                Message = "I would love to adopt Bella.",
                Status = AdoptionRequestStatus.Rejected,
                CreatedOn = DateTime.UtcNow
            };

            context.AdoptionRequests.Add(rejectedRequest);
            await context.SaveChangesAsync();

            PetModerationService service = new PetModerationService(context);

            // Act
            ServiceResult result = await service.RestoreAsync(pet.Id);

            // Assert
            Assert.True(result.IsSuccess);

            await using var verificationContext = database.CreateContext();

            Pet? savedPet = await verificationContext.Pets
                .FindAsync(pet.Id);

            Assert.NotNull(savedPet);
            Assert.Equal(PetStatus.Available, savedPet.Status);

            AdoptionRequest? savedRequest = await verificationContext.AdoptionRequests
                    .FindAsync(rejectedRequest.Id);

            Assert.NotNull(savedRequest);
            Assert.Equal(AdoptionRequestStatus.Rejected, savedRequest.Status);
        }

        [Fact]
        public async Task HideAsync_WhenPetIsAdopted_ShouldFailWithoutChangingStatus()
        {
            // Arrange
            using var database = new TestDatabaseHelper();
            await using var context = database.CreateContext();

            ApplicationUser owner = new ApplicationUser
            {
                Id = "adopted-moderation-owner",
                UserName = "adopted-moderation@test.com",
                Email = "adopted-moderation@test.com"
            };

            context.Users.Add(owner);
            await context.SaveChangesAsync();

            Pet pet = new Pet
            {
                Name = "Max",
                Species = "Dog",
                Description = "An adopted dog.",
                Location = "Sofia",
                OwnerId = owner.Id,
                Status = PetStatus.Adopted,
                CreatedOn = DateTime.UtcNow
            };

            context.Pets.Add(pet);
            await context.SaveChangesAsync();

            PetModerationService service = new PetModerationService(context);

            // Act
            ServiceResult result = await service.HideAsync(pet.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.PetCannotBeHidden, result.ErrorKey);

            await using var verificationContext = database.CreateContext();

            Pet? savedPet = await verificationContext.Pets.FindAsync(pet.Id);

            Assert.NotNull(savedPet);
            Assert.Equal(PetStatus.Adopted, savedPet.Status);
        }

        [Fact]
        public async Task HideAsync_WhenPetIsAlreadyHidden_ShouldFail()
        {
            // Arrange
            using var database = new TestDatabaseHelper();
            await using var context = database.CreateContext();

            ApplicationUser owner = new ApplicationUser
            {
                Id = "already-hidden-owner",
                UserName = "already-hidden@test.com",
                Email = "already-hidden@test.com"
            };

            context.Users.Add(owner);
            await context.SaveChangesAsync();

            Pet pet = new Pet
            {
                Name = "Bella",
                Species = "Cat",
                Description = "A hidden listing.",
                Location = "Varna",
                OwnerId = owner.Id,
                Status = PetStatus.Hidden,
                CreatedOn = DateTime.UtcNow
            };

            context.Pets.Add(pet);
            await context.SaveChangesAsync();

            PetModerationService service = new PetModerationService(context);

            // Act
            var result = await service.HideAsync(pet.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.PetAlreadyHidden, result.ErrorKey);

            await using var verificationContext = database.CreateContext();

            Pet? savedPet = await verificationContext.Pets.FindAsync(pet.Id);

            Assert.NotNull(savedPet);
            Assert.Equal(PetStatus.Hidden, savedPet.Status);
        }

        [Fact]
        public async Task RestoreAsync_WhenPetIsAvailable_ShouldFailWithoutChangingStatus()
        {
            // Arrange
            using var database = new TestDatabaseHelper();
            await using var context = database.CreateContext();

            ApplicationUser owner = new ApplicationUser
            {
                Id = "available-restore-owner",
                UserName = "available-restore@test.com",
                Email = "available-restore@test.com"
            };

            context.Users.Add(owner);
            await context.SaveChangesAsync();

            Pet pet = new Pet
            {
                Name = "Luna",
                Species = "Cat",
                Description = "An available cat.",
                Location = "Plovdiv",
                OwnerId = owner.Id,
                Status = PetStatus.Available,
                CreatedOn = DateTime.UtcNow
            };

            context.Pets.Add(pet);
            await context.SaveChangesAsync();

            PetModerationService service = new PetModerationService(context);

            // Act
            ServiceResult result = await service.RestoreAsync(pet.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.PetNotHidden, result.ErrorKey);

            await using var verificationContext = database.CreateContext();

            Pet? savedPet = await verificationContext.Pets.FindAsync(pet.Id);

            Assert.NotNull(savedPet);
            Assert.Equal(PetStatus.Available, savedPet.Status);
        }

        [Fact]
        public async Task HideAsync_WhenConcurrencyConflictOccurs_ShouldReturnFailureAndRollback()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            int petId;
            int requestId;

            // Seed data using a normal DbContext, without the interceptor.
            await using (var setupContext = database.CreateContext())
            {
                ApplicationUser owner = new()
                {
                    Id = "concurrency-hide-owner",
                    UserName = "concurrency-hide-owner@test.com",
                    Email = "concurrency-hide-owner@test.com"
                };

                ApplicationUser applicant = new()
                {
                    Id = "concurrency-hide-applicant",
                    UserName = "concurrency-hide-applicant@test.com",
                    Email = "concurrency-hide-applicant@test.com"
                };

                setupContext.Users.AddRange(owner, applicant);

                Pet pet = new()
                {
                    Name = "Luna",
                    Species = "Cat",
                    Description = "A friendly cat.",
                    Location = "Varna",
                    Status = PetStatus.Available,
                    OwnerId = owner.Id,
                    CreatedOn = DateTime.UtcNow
                };

                setupContext.Pets.Add(pet);
                await setupContext.SaveChangesAsync();

                AdoptionRequest request = new()
                {
                    PetId = pet.Id,
                    ApplicantId = applicant.Id,
                    Message = "I would love to adopt Luna.",
                    Status = AdoptionRequestStatus.Pending,
                    CreatedOn = DateTime.UtcNow
                };

                setupContext.AdoptionRequests.Add(request);
                await setupContext.SaveChangesAsync();

                petId = pet.Id;
                requestId = request.Id;
            }

            PetStatusConflictInterceptor interceptor = new();

            await using var conflictContext = database.CreateContextWithInterceptor(interceptor);

            PetModerationService service = new PetModerationService(conflictContext);

            // Act
            ServiceResult result = await service.HideAsync(petId);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.ConcurrencyConflict, result.ErrorKey);

            await using ApplicationDbContext verificationContext = database.CreateContext();

            Pet savedPet = await verificationContext.Pets
                .SingleAsync(p => p.Id == petId);

            AdoptionRequest savedRequest = await verificationContext.AdoptionRequests
                    .SingleAsync(r => r.Id == requestId);

            Assert.Equal(PetStatus.Available, savedPet.Status);

            Assert.Equal(AdoptionRequestStatus.Pending, savedRequest.Status);
        }

        [Fact]
        public async Task RestoreAsync_WhenConcurrencyConflictOccurs_ShouldReturnFailureAndPreserveStatus()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            int petId;

            // Seed the database without the interceptor.
            await using (ApplicationDbContext setupContext = database.CreateContext())
            {
                ApplicationUser owner = new()
                {
                    Id = "concurrency-restore-owner",
                    UserName = "concurrency-restore-owner@test.com",
                    Email = "concurrency-restore-owner@test.com"
                };

                setupContext.Users.Add(owner);

                Pet pet = new()
                {
                    Name = "Bella",
                    Species = "Dog",
                    Description = "A hidden listing.",
                    Location = "Sofia",
                    Status = PetStatus.Hidden,
                    OwnerId = owner.Id,
                    CreatedOn = DateTime.UtcNow
                };

                setupContext.Pets.Add(pet);
                await setupContext.SaveChangesAsync();

                petId = pet.Id;
            }

            PetStatusConflictInterceptor interceptor = new();

            await using ApplicationDbContext conflictContext = database.CreateContextWithInterceptor(interceptor);

            PetModerationService service = new PetModerationService(conflictContext);

            // Act
            ServiceResult result = await service.RestoreAsync(petId);

            // Assert
            Assert.False(result.IsSuccess);

            Assert.Equal(ServiceErrorKeys.ConcurrencyConflict, result.ErrorKey);

            // Verify that the pet remains hidden.
            await using var verificationContext = database.CreateContext();

            Pet savedPet = await verificationContext.Pets
                .SingleAsync(p => p.Id == petId);

            Assert.Equal(PetStatus.Hidden, savedPet.Status);
        }

        [Fact]
        public async Task HideAsync_WithPendingReports_ShouldResolveReportsAndRejectRequests()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser owner = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "owner@test.com",
                Email = "owner@test.com"
            };

            ApplicationUser reporter1 = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "reporter1@test.com",
                Email = "reporter1@test.com"
            };

            ApplicationUser reporter2 = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "reporter2@test.com",
                Email = "reporter2@test.com"
            };

            ApplicationUser applicant = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "applicant@test.com",
                Email = "applicant@test.com"
            };

            database.Context.Users.AddRange(owner, reporter1, reporter2, applicant);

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

            DateTime dismissedOn = DateTime.UtcNow.AddDays(-2);

            PetReport pending1 = new PetReport
            {
                PetId = pet.Id,
                ReporterId = reporter1.Id,
                Reason = PetReportReason.SuspiciousListing,
                Status = PetReportStatus.Pending
            };

            PetReport pending2 = new PetReport
            {
                PetId = pet.Id,
                ReporterId = reporter2.Id,
                Reason = PetReportReason.MisleadingInformation,
                Status = PetReportStatus.Pending
            };

            PetReport dismissed = new PetReport
            {
                PetId = pet.Id,
                ReporterId = reporter1.Id,
                Reason = PetReportReason.Other,
                Status = PetReportStatus.Dismissed,
                ReviewedOn = dismissedOn
            };

            AdoptionRequest request = new AdoptionRequest
            {
                PetId = pet.Id,
                ApplicantId = applicant.Id,
                Message = "I would like to adopt Buddy.",
                Status = AdoptionRequestStatus.Pending
            };

            database.Context.PetReports.AddRange(pending1, pending2, dismissed);

            database.Context.AdoptionRequests.Add(request);

            await database.Context.SaveChangesAsync();

            PetModerationService service = new PetModerationService(database.Context);

            // Act
            ServiceResult result = await service.HideAsync(pet.Id);

            // Assert
            Assert.True(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            Pet savedPet = await verificationContext.Pets
                .AsNoTracking()
                .SingleAsync(p => p.Id == pet.Id);

            Assert.Equal(PetStatus.Hidden, savedPet.Status);

            PetReport[] savedReports = await verificationContext.PetReports
                .AsNoTracking()
                .Where(r => r.PetId == pet.Id)
                .ToArrayAsync();

            Assert.Equal(3, savedReports.Length);

            PetReport[] resolvedReports = savedReports
                .Where(r => r.Status == PetReportStatus.Resolved)
                .ToArray();

            Assert.Equal(2, resolvedReports.Length);

            Assert.All(resolvedReports, report =>
            {
                Assert.NotNull(report.ReviewedOn);
                Assert.True(report.ReviewedOn <= DateTime.UtcNow);
            });

            Assert.Single(resolvedReports.Select(r => r.ReviewedOn).Distinct());

            PetReport savedDismissed = Assert.Single(savedReports, r => r.Status == PetReportStatus.Dismissed);

            Assert.Equal(dismissedOn, savedDismissed.ReviewedOn);

            AdoptionRequest savedRequest = await verificationContext.AdoptionRequests
                    .AsNoTracking()
                    .SingleAsync(r => r.Id == request.Id);

            Assert.Equal(AdoptionRequestStatus.Rejected, savedRequest.Status);
        }

    }
}