namespace AdoptAPet.Services.Core.Tests.Services
{
    using Microsoft.EntityFrameworkCore;
    using AdoptAPet.Common;
    using AdoptAPet.Data;
    using AdoptAPet.Data.Models;
    using AdoptAPet.Data.Models.Enums;
    using AdoptAPet.Service.DTOs;
    using AdoptAPet.Service.Results;
    using AdoptAPet.Service.Services;
    using AdoptAPet.Services.Core.Tests.Helpers;

    public class AdoptionRequestServiceTests
    {
        [Fact]
        public async Task CreateAsync_WhenApplicantOwnsPet_ShouldReturnCannotAdoptOwnPet()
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
                Description = "A friendly dog looking for a loving home.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id,
                CreatedOn = DateTime.UtcNow
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            AdoptionRequestService service =
                new AdoptionRequestService(database.Context);

            CreateAdoptionRequestDto dto = new CreateAdoptionRequestDto
            {
                PetId = pet.Id,
                Message = "I would like to adopt this lovely dog."
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, owner.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(
                ServiceErrorKeys.CannotAdoptOwnPet,
                result.ErrorKey);

            using ApplicationDbContext verificationContext =
                database.CreateContext();

            bool requestExists = await verificationContext.AdoptionRequests
                .AnyAsync();

            Assert.False(requestExists);
        }

        [Fact]
        public async Task CreateAsync_WithValidData_ShouldSavePendingRequest()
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
                Description = "A friendly dog looking for a loving home.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id,
                CreatedOn = DateTime.UtcNow
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            AdoptionRequestService service = new AdoptionRequestService(database.Context);

            CreateAdoptionRequestDto dto = new CreateAdoptionRequestDto
            {
                PetId = pet.Id,
                Message = "  I would love to adopt Buddy.  "
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, applicant.Id);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.True(result.Data > 0);

            using ApplicationDbContext verificationContext = database.CreateContext();

            AdoptionRequest? savedRequest = await verificationContext.AdoptionRequests
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.Id == result.Data);

            Assert.NotNull(savedRequest);
            Assert.Equal(pet.Id, savedRequest.PetId);
            Assert.Equal(applicant.Id, savedRequest.ApplicantId);
            Assert.Equal(
                "I would love to adopt Buddy.",
                savedRequest.Message);
            Assert.Equal(
                AdoptionRequestStatus.Pending,
                savedRequest.Status);

            PetStatus savedPetStatus = await verificationContext.Pets
                .Where(p => p.Id == pet.Id)
                .Select(p => p.Status)
                .SingleAsync();

            Assert.Equal(PetStatus.Available, savedPetStatus);
        }

        [Fact]
        public async Task CreateAsync_WhenPendingRequestExists_ShouldReturnDuplicateRequest()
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

            AdoptionRequest existingRequest = new AdoptionRequest
            {
                PetId = pet.Id,
                ApplicantId = applicant.Id,
                Message = "My first adoption request.",
                Status = AdoptionRequestStatus.Pending,
                CreatedOn = DateTime.UtcNow
            };

            database.Context.AdoptionRequests.Add(existingRequest);
            await database.Context.SaveChangesAsync();

            AdoptionRequestService service = new AdoptionRequestService(database.Context);

            CreateAdoptionRequestDto dto = new CreateAdoptionRequestDto
            {
                PetId = pet.Id,
                Message = "I would like to submit another request."
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, applicant.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(
                ServiceErrorKeys.DuplicateRequest,
                result.ErrorKey);

            using ApplicationDbContext verificationContext =
                database.CreateContext();

            int requestCount = await verificationContext.AdoptionRequests
                .CountAsync(r => r.PetId == pet.Id && r.ApplicantId == applicant.Id);

            Assert.Equal(1, requestCount);
        }

        [Fact]
        public async Task CancelAsync_WhenApplicantCancelsPendingRequest_ShouldSucceed()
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

            AdoptionRequestService service = new AdoptionRequestService(database.Context);

            // Act
            ServiceResult result = await service.CancelAsync(request.Id, applicant.Id);

            // Assert
            Assert.True(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            AdoptionRequest? savedRequest = await verificationContext.AdoptionRequests
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.Id == request.Id);

            Assert.NotNull(savedRequest);
            Assert.Equal(
                AdoptionRequestStatus.Cancelled,
                savedRequest.Status);

            PetStatus savedPetStatus = await verificationContext.Pets
                .Where(p => p.Id == pet.Id)
                .Select(p => p.Status)
                .SingleAsync();

            Assert.Equal(PetStatus.Available, savedPetStatus);
        }

        [Fact]
        public async Task CancelAsync_WhenUserIsNotApplicant_ShouldReturnUnauthorized()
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

            ApplicationUser anotherUser = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "another@test.com",
                Email = "another@test.com"
            };

            database.Context.Users.AddRange(owner, applicant, anotherUser);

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

            AdoptionRequestService service = new AdoptionRequestService(database.Context);

            // Act
            ServiceResult result = await service.CancelAsync(request.Id, anotherUser.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(
                ServiceErrorKeys.Unauthorized,
                result.ErrorKey);

            using ApplicationDbContext verificationContext = database.CreateContext();

            AdoptionRequest? savedRequest = await verificationContext.AdoptionRequests
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.Id == request.Id);

            Assert.NotNull(savedRequest);
            Assert.Equal(
                AdoptionRequestStatus.Pending,
                savedRequest.Status);
        }

        [Fact]
        public async Task CancelAsync_WhenRequestIsApproved_ShouldReturnRequestNotPending()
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
                Status = PetStatus.Adopted,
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
                Status = AdoptionRequestStatus.Approved,
                CreatedOn = DateTime.UtcNow
            };

            database.Context.AdoptionRequests.Add(request);
            await database.Context.SaveChangesAsync();

            AdoptionRequestService service = new AdoptionRequestService(database.Context);

            // Act
            ServiceResult result = await service.CancelAsync(request.Id, applicant.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(
                ServiceErrorKeys.RequestNotPending,
                result.ErrorKey);

            using ApplicationDbContext verificationContext = database.CreateContext();

            AdoptionRequest? savedRequest = await verificationContext.AdoptionRequests
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.Id == request.Id);

            Assert.NotNull(savedRequest);
            Assert.Equal(
                AdoptionRequestStatus.Approved,
                savedRequest.Status);

            PetStatus savedPetStatus = await verificationContext.Pets
                .Where(p => p.Id == pet.Id)
                .Select(p => p.Status)
                .SingleAsync();

            Assert.Equal(PetStatus.Adopted, savedPetStatus);
        }

        [Fact]
        public async Task RejectAsync_WhenOwnerRejectsPendingRequest_ShouldSucceed()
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

            AdoptionRequestService service = new AdoptionRequestService(database.Context);

            // Act
            ServiceResult result = await service.RejectAsync(request.Id, owner.Id);

            // Assert
            Assert.True(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            AdoptionRequest? savedRequest = await verificationContext.AdoptionRequests
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.Id == request.Id);

            Assert.NotNull(savedRequest);
            Assert.Equal(
                AdoptionRequestStatus.Rejected,
                savedRequest.Status);

            PetStatus savedPetStatus = await verificationContext.Pets
                .Where(p => p.Id == pet.Id)
                .Select(p => p.Status)
                .SingleAsync();

            Assert.Equal(PetStatus.Available, savedPetStatus);
        }

        [Fact]
        public async Task RejectAsync_WhenUserIsNotPetOwner_ShouldReturnUnauthorized()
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

            AdoptionRequestService service = new AdoptionRequestService(database.Context);

            // Act
            // The applicant attempts to reject their own request.
            ServiceResult result = await service.RejectAsync(request.Id, applicant.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(
                ServiceErrorKeys.Unauthorized,
                result.ErrorKey);

            using ApplicationDbContext verificationContext = database.CreateContext();

            AdoptionRequest? savedRequest = await verificationContext.AdoptionRequests
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.Id == request.Id);

            Assert.NotNull(savedRequest);
            Assert.Equal(
                AdoptionRequestStatus.Pending,
                savedRequest.Status);

            PetStatus savedPetStatus = await verificationContext.Pets
                .Where(p => p.Id == pet.Id)
                .Select(p => p.Status)
                .SingleAsync();

            Assert.Equal(PetStatus.Available, savedPetStatus);
        }

        [Fact]
        public async Task ApproveAsync_WhenOwnerApprovesRequest_ShouldAdoptPetAndRejectOtherRequests()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser owner = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "owner@test.com",
                Email = "owner@test.com"
            };

            ApplicationUser firstApplicant = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "first@test.com",
                Email = "first@test.com"
            };

            ApplicationUser secondApplicant = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "second@test.com",
                Email = "second@test.com"
            };

            database.Context.Users.AddRange(owner, firstApplicant, secondApplicant);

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

            AdoptionRequest approvedRequest = new AdoptionRequest
            {
                PetId = pet.Id,
                ApplicantId = firstApplicant.Id,
                Message = "I would love to adopt Buddy.",
                Status = AdoptionRequestStatus.Pending,
                CreatedOn = DateTime.UtcNow
            };

            AdoptionRequest competingRequest = new AdoptionRequest
            {
                PetId = pet.Id,
                ApplicantId = secondApplicant.Id,
                Message = "I would also love to adopt Buddy.",
                Status = AdoptionRequestStatus.Pending,
                CreatedOn = DateTime.UtcNow
            };

            database.Context.AdoptionRequests.AddRange(approvedRequest, competingRequest);

            await database.Context.SaveChangesAsync();

            AdoptionRequestService service = new AdoptionRequestService(database.Context);

            // Act
            ServiceResult result = await service.ApproveAsync(approvedRequest.Id, owner.Id);

            // Assert
            Assert.True(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            AdoptionRequest? savedApprovedRequest = await verificationContext.AdoptionRequests
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.Id == approvedRequest.Id);

            AdoptionRequest? savedCompetingRequest = await verificationContext.AdoptionRequests
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.Id == competingRequest.Id);

            Assert.NotNull(savedApprovedRequest);
            Assert.NotNull(savedCompetingRequest);

            Assert.Equal(
                AdoptionRequestStatus.Approved,
                savedApprovedRequest.Status);

            Assert.Equal(
                AdoptionRequestStatus.Rejected,
                savedCompetingRequest.Status);

            PetStatus savedPetStatus = await verificationContext.Pets
                .Where(p => p.Id == pet.Id)
                .Select(p => p.Status)
                .SingleAsync();

            Assert.Equal(PetStatus.Adopted, savedPetStatus);
        }

        [Fact]
        public async Task ApproveAsync_WhenUserIsNotPetOwner_ShouldReturnUnauthorized()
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

            AdoptionRequestService service = new AdoptionRequestService(database.Context);

            // Act
            // The applicant attempts to approve their own request.
            ServiceResult result = await service.ApproveAsync(request.Id, applicant.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(
                ServiceErrorKeys.Unauthorized,
                result.ErrorKey);

            using ApplicationDbContext verificationContext = database.CreateContext();

            AdoptionRequest? savedRequest = await verificationContext.AdoptionRequests
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.Id == request.Id);

            Assert.NotNull(savedRequest);
            Assert.Equal(
                AdoptionRequestStatus.Pending,
                savedRequest.Status);

            PetStatus savedPetStatus = await verificationContext.Pets
                .Where(p => p.Id == pet.Id)
                .Select(p => p.Status)
                .SingleAsync();

            Assert.Equal(PetStatus.Available, savedPetStatus);
        }
    }
}