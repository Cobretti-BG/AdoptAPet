namespace AdoptAPet.Services.Core.Tests.Services
{
    using Microsoft.EntityFrameworkCore;

    using Data;
    using Data.Models;
    using Data.Models.Enums;

    using Common.DTOs;
    using Common.Errors;

    using Core.Services;

    using Helpers;

    using Xunit;
    using AdoptAPet.Services.Common.Results;

    public class PetReportServiceTests
    {
        [Fact]
        public async Task CreateAsync_WithMissingReporterId_ShouldReturnUserNotAuthenticated()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetModerationService moderationService = new PetModerationService(database.Context);

            PetReportService service = new PetReportService(database.Context, moderationService);

            CreatePetReportDto dto = new CreatePetReportDto
            {
                PetId = 1,
                Reason = PetReportReason.SuspiciousListing,
                Description = "This listing appears suspicious."
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, string.Empty);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.UserNotAuthenticated, result.ErrorKey);
        }

        [Fact]
        public async Task CreateAsync_WithValidData_ShouldSavePendingReport()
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

            PetModerationService moderationService = new PetModerationService(database.Context);

            PetReportService service = new PetReportService(database.Context, moderationService);

            CreatePetReportDto dto = new CreatePetReportDto
            {
                PetId = pet.Id,
                Reason = PetReportReason.SuspiciousListing,
                Description = "  The listing information looks suspicious.  "
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, reporter.Id);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.True(result.Data > 0);

            using ApplicationDbContext verificationContext = database.CreateContext();

            PetReport? savedReport = await verificationContext.PetReports
                .AsNoTracking()
                .SingleOrDefaultAsync(r => r.Id == result.Data);

            Assert.NotNull(savedReport);
            Assert.Equal(pet.Id, savedReport.PetId);
            Assert.Equal(reporter.Id, savedReport.ReporterId);
            Assert.Equal(PetReportReason.SuspiciousListing, savedReport.Reason);
            Assert.Equal("The listing information looks suspicious.", savedReport.Description);
            Assert.Equal(PetReportStatus.Pending, savedReport.Status);
            Assert.Null(savedReport.ReviewedOn);
            Assert.True(savedReport.CreatedOn <= DateTime.UtcNow);
        }

        [Fact]
        public async Task CreateAsync_WithNullDto_ShouldReturnValidationFailed()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetModerationService moderationService =
                new PetModerationService(database.Context);

            PetReportService service =
                new PetReportService(database.Context, moderationService);

            // Act
            var result = await service.CreateAsync(null!, "reporter-id");

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(
                ServiceErrorKeys.ValidationFailed,
                result.ErrorKey);
        }

        [Fact]
        public async Task CreateAsync_WithInvalidReason_ShouldReturnValidationFailed()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetReportService service = new PetReportService(
                database.Context,
                new PetModerationService(database.Context));

            CreatePetReportDto dto = new CreatePetReportDto
            {
                PetId = 1,
                Reason = (PetReportReason)999
            };

            // Act
            var result = await service.CreateAsync(dto, "reporter-id");

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(
                ServiceErrorKeys.ValidationFailed,
                result.ErrorKey);
        }

        [Fact]
        public async Task CreateAsync_WithTooLongDescription_ShouldReturnValidationFailed()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetReportService service = new PetReportService(database.Context, new PetModerationService(database.Context));

            CreatePetReportDto dto = new CreatePetReportDto
            {
                PetId = 1,
                Reason = PetReportReason.Other,
                Description = new string('A', 1001)
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, "reporter-id");

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.ValidationFailed, result.ErrorKey);
        }

        [Fact]
        public async Task CreateAsync_WithNonexistentReporter_ShouldReturnUserNotFound()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetReportService service = new PetReportService(database.Context, new PetModerationService(database.Context));

            CreatePetReportDto dto = new CreatePetReportDto
            {
                PetId = 1,
                Reason = PetReportReason.SuspiciousListing
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, Guid.NewGuid().ToString());

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.UserNotFound, result.ErrorKey);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task CreateAsync_WithInvalidPetId_ShouldReturnPetNotFound(int petId)
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetReportService service = new PetReportService(database.Context, new PetModerationService(database.Context));

            CreatePetReportDto dto = new CreatePetReportDto
            {
                PetId = petId,
                Reason = PetReportReason.SuspiciousListing
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, "reporter-id");

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.PetNotFound, result.ErrorKey);
        }

        [Fact]
        public async Task CreateAsync_WithOwnPet_ShouldReturnCannotReportOwnPet()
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
                Description = "A friendly dog.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            PetReportService service = new PetReportService(database.Context, new PetModerationService(database.Context));

            CreatePetReportDto dto = new CreatePetReportDto
            {
                PetId = pet.Id,
                Reason = PetReportReason.SuspiciousListing
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, owner.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.CannotReportOwnPet, result.ErrorKey);
            Assert.False(await database.Context.PetReports.AnyAsync(r => r.PetId == pet.Id));
        }

        [Theory]
        [InlineData(PetStatus.Adopted)]
        [InlineData(PetStatus.Hidden)]
        public async Task CreateAsync_WithUnavailablePet_ShouldReturnPetNotAvailable(PetStatus status)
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
                Description = "A friendly dog.",
                Location = "Sofia",
                Status = status,
                OwnerId = owner.Id
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            PetReportService service = new PetReportService(database.Context, new PetModerationService(database.Context));

            CreatePetReportDto dto = new CreatePetReportDto
            {
                PetId = pet.Id,
                Reason = PetReportReason.SuspiciousListing
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, reporter.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.PetNotAvailable, result.ErrorKey);

            Assert.False(await database.Context.PetReports.AnyAsync(r => r.PetId == pet.Id && r.ReporterId == reporter.Id));
        }

        [Fact]
        public async Task CreateAsync_WithExistingPendingReport_ShouldRejectDuplicate()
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
                Description = "A friendly dog.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id
            };

            database.Context.Pets.Add(pet);

            await database.Context.SaveChangesAsync();

            database.Context.PetReports.Add(new PetReport
            {
                PetId = pet.Id,
                ReporterId = reporter.Id,
                Reason = PetReportReason.SuspiciousListing,
                Status = PetReportStatus.Pending
            });

            await database.Context.SaveChangesAsync();

            PetReportService service = new PetReportService(database.Context, new PetModerationService(database.Context));

            CreatePetReportDto dto = new CreatePetReportDto
            {
                PetId = pet.Id,
                Reason = PetReportReason.MisleadingInformation,
                Description = "Another report."
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, reporter.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.ReportAlreadyPending, result.ErrorKey);

            Assert.Equal(1, await database.Context.PetReports.CountAsync());
        }

        [Fact]
        public async Task CreateAsync_AfterPreviousReportDismissed_ShouldAllowNewReport()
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
                Description = "A friendly dog.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            database.Context.PetReports.Add(new PetReport
            {
                PetId = pet.Id,
                ReporterId = reporter.Id,
                Reason = PetReportReason.SuspiciousListing,
                Status = PetReportStatus.Dismissed,
                ReviewedOn = DateTime.UtcNow
            });

            await database.Context.SaveChangesAsync();

            PetReportService service = new PetReportService(database.Context, new PetModerationService(database.Context));

            CreatePetReportDto dto = new CreatePetReportDto
            {
                PetId = pet.Id,
                Reason = PetReportReason.MisleadingInformation,
                Description = "New information has appeared."
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, reporter.Id);

            // Assert
            Assert.True(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            Assert.Equal(2, await verificationContext.PetReports.CountAsync());

            Assert.Equal(1, await verificationContext.PetReports.CountAsync(r => r.PetId == pet.Id && 
                                                                                 r.ReporterId == reporter.Id &&
                                                                                 r.Status == PetReportStatus.Pending));

            Assert.Equal(1, await verificationContext.PetReports.CountAsync(r => r.PetId == pet.Id &&
                                                                                 r.ReporterId == reporter.Id &&
                                                                                 r.Status == PetReportStatus.Dismissed));
        }

        [Fact]
        public async Task GetPendingAsync_WithNoReports_ShouldReturnEmptyCollection()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetReportService service = new PetReportService(database.Context, new PetModerationService(database.Context));

            // Act
            ServiceResult<IReadOnlyCollection<PetReportDto>> result = await service.GetPendingAsync();

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);
            Assert.Empty(result.Data);
        }

        [Fact]
        public async Task GetPendingAsync_WithMixedStatuses_ShouldReturnOnlyPendingNewestFirst()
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
                Description = "A friendly dog.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            DateTime now = DateTime.UtcNow;

            PetReport olderPending = new PetReport
            {
                PetId = pet.Id,
                ReporterId = reporter.Id,
                Reason = PetReportReason.MisleadingInformation,
                Status = PetReportStatus.Pending,
                CreatedOn = now.AddDays(-2)
            };

            PetReport newerPending = new PetReport
            {
                PetId = pet.Id,
                ReporterId = owner.Id,
                Reason = PetReportReason.SuspiciousListing,
                Description = "Please review this listing.",
                Status = PetReportStatus.Pending,
                CreatedOn = now.AddHours(-1)
            };

            PetReport dismissed = new PetReport
            {
                PetId = pet.Id,
                ReporterId = reporter.Id,
                Reason = PetReportReason.Other,
                Status = PetReportStatus.Dismissed,
                CreatedOn = now,
                ReviewedOn = now
            };

            database.Context.PetReports.AddRange(olderPending, newerPending, dismissed);

            await database.Context.SaveChangesAsync();

            PetReportService service = new PetReportService(database.Context, new PetModerationService(database.Context));

            // Act
            ServiceResult<IReadOnlyCollection<PetReportDto>> result = await service.GetPendingAsync();

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);
            Assert.Equal(2, result.Data.Count);

            PetReportDto[] reports = result.Data.ToArray();

            Assert.Equal(newerPending.Id, reports[0].Id);
            Assert.Equal(olderPending.Id, reports[1].Id);

            Assert.All(reports, report => Assert.Equal(PetReportStatus.Pending, report.Status));

            Assert.Equal("Buddy", reports[0].PetName);
            Assert.Equal("Please review this listing.", reports[0].Description);
        }

        [Fact]
        public async Task DismissAsync_WithPendingReport_ShouldDismissWithoutHidingPet()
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
                Description = "A friendly dog.",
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
                Status = PetReportStatus.Pending
            };

            database.Context.PetReports.Add(report);
            await database.Context.SaveChangesAsync();

            PetReportService service = new PetReportService(database.Context, new PetModerationService(database.Context));

            // Act
            ServiceResult result = await service.DismissAsync(report.Id);

            // Assert
            Assert.True(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            PetReport savedReport = await verificationContext.PetReports
                .SingleAsync(r => r.Id == report.Id);

            Pet savedPet = await verificationContext.Pets
                .SingleAsync(p => p.Id == pet.Id);

            Assert.Equal(PetReportStatus.Dismissed, savedReport.Status);
            Assert.NotNull(savedReport.ReviewedOn);
            Assert.True(savedReport.ReviewedOn <= DateTime.UtcNow);

            Assert.Equal(PetStatus.Available, savedPet.Status);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(999999)]
        public async Task DismissAsync_WithMissingReport_ShouldReturnReportNotFound(int reportId)
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetReportService service = new PetReportService(database.Context, new PetModerationService(database.Context));

            // Act
            ServiceResult result = await service.DismissAsync(reportId);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.ReportNotFound, result.ErrorKey);
        }

        [Theory]
        [InlineData(PetReportStatus.Dismissed)]
        [InlineData(PetReportStatus.Resolved)]
        public async Task DismissAsync_WithReviewedReport_ShouldReturnReportAlreadyReviewed(PetReportStatus status)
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
                Description = "A friendly dog.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            DateTime reviewedOn = DateTime.UtcNow.AddDays(-1);

            PetReport report = new PetReport
            {
                PetId = pet.Id,
                ReporterId = reporter.Id,
                Reason = PetReportReason.SuspiciousListing,
                Status = status,
                ReviewedOn = reviewedOn
            };

            database.Context.PetReports.Add(report);
            await database.Context.SaveChangesAsync();

            PetReportService service = new PetReportService(database.Context, new PetModerationService(database.Context));

            // Act
            ServiceResult result = await service.DismissAsync(report.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.ReportAlreadyReviewed, result.ErrorKey);

            using ApplicationDbContext verificationContext = database.CreateContext();

            PetReport savedReport = await verificationContext.PetReports
                .SingleAsync(r => r.Id == report.Id);

            Assert.Equal(status, savedReport.Status);
            Assert.Equal(reviewedOn, savedReport.ReviewedOn);
        }

        [Fact]
        public async Task ResolveAsync_WithPendingReport_ShouldHidePetAndRejectPendingRequests()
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

            ApplicationUser applicant = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "applicant@test.com",
                Email = "applicant@test.com"
            };

            database.Context.Users.AddRange(owner, reporter, applicant);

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
                Description = "This listing appears suspicious.",
                Status = PetReportStatus.Pending
            };

            AdoptionRequest adoptionRequest = new AdoptionRequest
            {
                PetId = pet.Id,
                ApplicantId = applicant.Id,
                Message = "I would like to adopt Buddy.",
                Status = AdoptionRequestStatus.Pending
            };

            database.Context.PetReports.Add(report);
            database.Context.AdoptionRequests.Add(adoptionRequest);

            await database.Context.SaveChangesAsync();

            PetReportService service = new PetReportService(database.Context, new PetModerationService(database.Context));

            // Act
            ServiceResult result = await service.ResolveAsync(report.Id);

            // Assert
            Assert.True(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            PetReport savedReport = await verificationContext.PetReports
                .AsNoTracking()
                .SingleAsync(r => r.Id == report.Id);

            Pet savedPet = await verificationContext.Pets
                .AsNoTracking()
                .SingleAsync(p => p.Id == pet.Id);

            AdoptionRequest savedRequest = await verificationContext.AdoptionRequests
                    .AsNoTracking()
                    .SingleAsync(r => r.Id == adoptionRequest.Id);

            Assert.Equal(PetReportStatus.Resolved, savedReport.Status);
            Assert.NotNull(savedReport.ReviewedOn);
            Assert.True(savedReport.ReviewedOn <= DateTime.UtcNow);

            Assert.Equal(PetStatus.Hidden, savedPet.Status);

            Assert.Equal(AdoptionRequestStatus.Rejected, savedRequest.Status);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(999999)]
        public async Task ResolveAsync_WithMissingReport_ShouldReturnReportNotFound(
            int reportId)
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            PetReportService service = new PetReportService(
                database.Context,
                new PetModerationService(database.Context));

            // Act
            var result = await service.ResolveAsync(reportId);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(
                ServiceErrorKeys.ReportNotFound,
                result.ErrorKey);

            Assert.Empty(await database.Context.PetReports.ToListAsync());
        }

        [Theory]
        [InlineData(PetReportStatus.Dismissed)]
        [InlineData(PetReportStatus.Resolved)]
        public async Task ResolveAsync_WithReviewedReport_ShouldReturnReportAlreadyReviewed(
            PetReportStatus status)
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
                Description = "A friendly dog.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            DateTime reviewedOn = DateTime.UtcNow.AddDays(-1);

            PetReport report = new PetReport
            {
                PetId = pet.Id,
                ReporterId = reporter.Id,
                Reason = PetReportReason.SuspiciousListing,
                Status = status,
                ReviewedOn = reviewedOn
            };

            database.Context.PetReports.Add(report);
            await database.Context.SaveChangesAsync();

            PetReportService service = new PetReportService(database.Context, new PetModerationService(database.Context));

            // Act
            ServiceResult result = await service.ResolveAsync(report.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.ReportAlreadyReviewed,result.ErrorKey);

            using ApplicationDbContext verificationContext = database.CreateContext();

            PetReport savedReport = await verificationContext.PetReports
                .AsNoTracking()
                .SingleAsync(r => r.Id == report.Id);

            Pet savedPet = await verificationContext.Pets
                .AsNoTracking()
                .SingleAsync(p => p.Id == pet.Id);

            Assert.Equal(status, savedReport.Status);
            Assert.Equal(reviewedOn, savedReport.ReviewedOn);
            Assert.Equal(PetStatus.Available, savedPet.Status);
        }

        [Theory]
        [InlineData(PetStatus.Hidden)]
        [InlineData(PetStatus.Adopted)]
        public async Task ResolveAsync_WhenPetCannotBeHidden_ShouldLeaveReportPending(PetStatus petStatus)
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
                Description = "A friendly dog.",
                Location = "Sofia",
                Status = petStatus,
                OwnerId = owner.Id
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            PetReport report = new PetReport
            {
                PetId = pet.Id,
                ReporterId = reporter.Id,
                Reason = PetReportReason.SuspiciousListing,
                Description = "Please review this listing.",
                Status = PetReportStatus.Pending
            };

            database.Context.PetReports.Add(report);
            await database.Context.SaveChangesAsync();

            PetReportService service = new PetReportService(database.Context, new PetModerationService(database.Context));

            // Act
            ServiceResult result = await service.ResolveAsync(report.Id);

            // Assert
            Assert.False(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            PetReport savedReport = await verificationContext.PetReports
                .AsNoTracking()
                .SingleAsync(r => r.Id == report.Id);

            Pet savedPet = await verificationContext.Pets
                .AsNoTracking()
                .SingleAsync(p => p.Id == pet.Id);

            Assert.Equal(PetReportStatus.Pending, savedReport.Status);
            Assert.Null(savedReport.ReviewedOn);

            Assert.Equal(petStatus, savedPet.Status);
        }

        [Fact]
        public async Task ResolveAsync_WhenReportUpdateFails_ShouldRollbackAllChanges()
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

            ApplicationUser applicant = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "applicant@test.com",
                Email = "applicant@test.com"
            };

            database.Context.Users.AddRange(owner, reporter, applicant);

            Pet pet = new Pet
            {
                Name = "Buddy",
                Species = "Dog",
                Description = "A friendly dog.",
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
                Status = PetReportStatus.Pending
            };

            AdoptionRequest adoptionRequest = new AdoptionRequest
            {
                PetId = pet.Id,
                ApplicantId = applicant.Id,
                Message = "I would like to adopt Buddy.",
                Status = AdoptionRequestStatus.Pending
            };

            database.Context.PetReports.Add(report);
            database.Context.AdoptionRequests.Add(adoptionRequest);
            await database.Context.SaveChangesAsync();

            /* Simulate a database failure when ResolveAsync tries
             to change the report from Pending to Resolved. */
            await database.Context.Database.ExecuteSqlRawAsync(
                """
                     CREATE TRIGGER FailPetReportResolution
                     BEFORE UPDATE OF Status ON PetReports
                     WHEN NEW.Status = 2
                     BEGIN
                         SELECT RAISE(ABORT, 'Simulated report update failure');
                     END;
                     """);

            PetReportService service = new PetReportService(database.Context, new PetModerationService(database.Context));

            // Act
            await Assert.ThrowsAsync<DbUpdateException>(() => service.ResolveAsync(report.Id));

            // Assert using a fresh context.
            using ApplicationDbContext verificationContext = database.CreateContext();

            PetReport savedReport = await verificationContext.PetReports
                .AsNoTracking()
                .SingleAsync(r => r.Id == report.Id);

            Pet savedPet = await verificationContext.Pets
                .AsNoTracking()
                .SingleAsync(p => p.Id == pet.Id);

            AdoptionRequest savedRequest = await verificationContext.AdoptionRequests
                    .AsNoTracking()
                    .SingleAsync(r => r.Id == adoptionRequest.Id);

            Assert.Equal(PetReportStatus.Pending, savedReport.Status);
            Assert.Null(savedReport.ReviewedOn);

            Assert.Equal(PetStatus.Available, savedPet.Status);

            Assert.Equal(AdoptionRequestStatus.Pending, savedRequest.Status);
        }

        [Fact]
        public async Task ResolveAsync_WithMultiplePendingReports_ShouldResolveAllForPet()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser owner = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "owner@test.com",
                Email = "owner@test.com"
            };

            ApplicationUser[] reporters = Enumerable.Range(1, 3)
                .Select(i => new ApplicationUser
                {
                    Id = Guid.NewGuid().ToString(),
                    UserName = $"reporter{i}@test.com",
                    Email = $"reporter{i}@test.com"
                })
                .ToArray();

            database.Context.Users.Add(owner);
            database.Context.Users.AddRange(reporters);

            Pet pet = new Pet
            {
                Name = "Buddy",
                Species = "Dog",
                Description = "A friendly dog.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            DateTime previousReviewDate = DateTime.UtcNow.AddDays(-2);

            PetReport firstReport = new PetReport
            {
                PetId = pet.Id,
                ReporterId = reporters[0].Id,
                Reason = PetReportReason.SuspiciousListing,
                Status = PetReportStatus.Pending
            };

            PetReport secondReport = new PetReport
            {
                PetId = pet.Id,
                ReporterId = reporters[1].Id,
                Reason = PetReportReason.MisleadingInformation,
                Status = PetReportStatus.Pending
            };

            PetReport thirdReport = new PetReport
            {
                PetId = pet.Id,
                ReporterId = reporters[2].Id,
                Reason = PetReportReason.InappropriateContent,
                Status = PetReportStatus.Pending
            };

            PetReport dismissedReport = new PetReport
            {
                PetId = pet.Id,
                ReporterId = reporters[0].Id,
                Reason = PetReportReason.Other,
                Status = PetReportStatus.Dismissed,
                ReviewedOn = previousReviewDate
            };

            database.Context.PetReports.AddRange(firstReport, secondReport, thirdReport, dismissedReport);

            await database.Context.SaveChangesAsync();

            PetReportService service = new PetReportService(database.Context, new PetModerationService(database.Context));

            // Act
            ServiceResult result = await service.ResolveAsync(secondReport.Id);

            // Assert
            Assert.True(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            PetReport[] savedReports = await verificationContext.PetReports
                .AsNoTracking()
                .Where(r => r.PetId == pet.Id)
                .OrderBy(r => r.Id)
                .ToArrayAsync();

            PetReport[] resolvedReports = savedReports
                .Where(r => r.Status == PetReportStatus.Resolved)
                .ToArray();

            Assert.Equal(4, savedReports.Length);
            Assert.Equal(3, resolvedReports.Length);

            Assert.All(resolvedReports, report =>
            {
                Assert.NotNull(report.ReviewedOn);
                Assert.True(report.ReviewedOn <= DateTime.UtcNow);
            });

            Assert.Single(resolvedReports.Select(r => r.ReviewedOn).Distinct());

            PetReport savedDismissed = Assert.Single(savedReports, r => r.Status == PetReportStatus.Dismissed);

            Assert.Equal(previousReviewDate, savedDismissed.ReviewedOn);

            Pet savedPet = await verificationContext.Pets
                .AsNoTracking()
                .SingleAsync(p => p.Id == pet.Id);

            Assert.Equal(PetStatus.Hidden, savedPet.Status);
        }

        [Fact]
        public async Task PetReport_WithConcurrentStatusUpdates_ShouldRejectSecondUpdate()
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
                Description = "A friendly dog.",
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
                Status = PetReportStatus.Pending
            };

            database.Context.PetReports.Add(report);
            await database.Context.SaveChangesAsync();

            // Simulate two administrators loading the same report.
            using ApplicationDbContext firstContext = database.CreateContext();

            using ApplicationDbContext secondContext = database.CreateContext();

            PetReport firstCopy = await firstContext.PetReports
                .SingleAsync(r => r.Id == report.Id);

            PetReport secondCopy = await secondContext.PetReports
                .SingleAsync(r => r.Id == report.Id);

            // Administrator 1 dismisses the report.
            firstCopy.Status = PetReportStatus.Dismissed;
            firstCopy.ReviewedOn = DateTime.UtcNow;

            await firstContext.SaveChangesAsync();

            // Administrator 2 attempts to resolve the stale report.
            secondCopy.Status = PetReportStatus.Resolved;
            secondCopy.ReviewedOn = DateTime.UtcNow;

            // Act & Assert
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => secondContext.SaveChangesAsync());

            // Verify that the first administrator's decision remains.
            using ApplicationDbContext verificationContext = database.CreateContext();

            PetReport savedReport = await verificationContext.PetReports
                .AsNoTracking()
                .SingleAsync(r => r.Id == report.Id);

            Assert.Equal(PetReportStatus.Dismissed, savedReport.Status);
        }

    }
}