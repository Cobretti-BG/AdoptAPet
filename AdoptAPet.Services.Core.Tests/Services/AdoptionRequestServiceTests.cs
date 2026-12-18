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

        [Fact]
        public async Task GetByApplicantAsync_ShouldReturnOnlyApplicantsRequestsOrderedByNewest()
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

            ApplicationUser anotherApplicant = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "another@test.com",
                Email = "another@test.com"
            };

            database.Context.Users.AddRange(owner, applicant, anotherApplicant);

            DateTime now = DateTime.UtcNow;

            Pet dog = new Pet
            {
                Name = "Buddy",
                Species = "Dog",
                Description = "A friendly dog looking for a home.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id,
                CreatedOn = now.AddDays(-10)
            };

            Pet cat = new Pet
            {
                Name = "Luna",
                Species = "Cat",
                Description = "A lovely cat looking for a home.",
                Location = "Plovdiv",
                Status = PetStatus.Available,
                OwnerId = owner.Id,
                CreatedOn = now.AddDays(-5)
            };

            database.Context.Pets.AddRange(dog, cat);
            await database.Context.SaveChangesAsync();

            AdoptionRequest olderRequest = new AdoptionRequest
            {
                PetId = dog.Id,
                ApplicantId = applicant.Id,
                Message = "I would love to adopt Buddy.",
                Status = AdoptionRequestStatus.Pending,
                CreatedOn = now.AddDays(-3)
            };

            AdoptionRequest newerRequest = new AdoptionRequest
            {
                PetId = cat.Id,
                ApplicantId = applicant.Id,
                Message = "I would love to adopt Luna.",
                Status = AdoptionRequestStatus.Rejected,
                CreatedOn = now.AddDays(-1)
            };

            AdoptionRequest anotherApplicantsRequest = new AdoptionRequest
            {
                PetId = dog.Id,
                ApplicantId = anotherApplicant.Id,
                Message = "I would also love to adopt Buddy.",
                Status = AdoptionRequestStatus.Pending,
                CreatedOn = now
            };

            database.Context.AdoptionRequests.AddRange(
                olderRequest,
                newerRequest,
                anotherApplicantsRequest);

            await database.Context.SaveChangesAsync();

            AdoptionRequestService service = new AdoptionRequestService(database.Context);

            // Act
            ServiceResult<IReadOnlyCollection<AdoptionRequestDto>> result = await service.GetByApplicantAsync(applicant.Id);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);
            Assert.Equal(2, result.Data.Count);

            AdoptionRequestDto[] requests = result.Data.ToArray();

            // Newest request first
            Assert.Equal(newerRequest.Id, requests[0].Id);
            Assert.Equal(cat.Id, requests[0].PetId);
            Assert.Equal("Luna", requests[0].PetName);
            Assert.Equal("Cat", requests[0].PetSpecies);
            Assert.Equal(applicant.Id, requests[0].ApplicantId);
            Assert.Equal("applicant@test.com", requests[0].ApplicantUserName);
            Assert.Equal(AdoptionRequestStatus.Rejected, requests[0].Status);

            // Older request second
            Assert.Equal(olderRequest.Id, requests[1].Id);
            Assert.Equal("Buddy", requests[1].PetName);
            Assert.Equal("Dog", requests[1].PetSpecies);
            Assert.Equal(AdoptionRequestStatus.Pending, requests[1].Status);

            // Another applicant's request must not appear
            Assert.DoesNotContain(
                requests,
                r => r.Id == anotherApplicantsRequest.Id);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task GetByApplicantAsync_WhenApplicantIdIsInvalid_ShouldReturnUserNotAuthenticated(string? invalidApplicantId)
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            AdoptionRequestService service =new AdoptionRequestService(database.Context);

            // Act
            var result = await service.GetByApplicantAsync(invalidApplicantId!);

            // Assert
            Assert.False(result.IsSuccess);

            Assert.Equal(
                ServiceErrorKeys.UserNotAuthenticated,
                result.ErrorKey);

            Assert.Null(result.Data);
        }

        [Fact]
        public async Task GetByPetOwnerAsync_ShouldReturnOnlyRequestsForOwnersPetOrderedByNewest()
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
                UserName = "anotherowner@test.com",
                Email = "anotherowner@test.com"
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

            database.Context.Users.AddRange(
                owner, anotherOwner, firstApplicant, secondApplicant);

            DateTime now = DateTime.UtcNow;

            Pet ownersPet = new Pet
            {
                Name = "Buddy",
                Species = "Dog",
                Description = "A friendly dog looking for a home.",
                Location = "Sofia",
                Status = PetStatus.Available,
                OwnerId = owner.Id,
                CreatedOn = now.AddDays(-10)
            };

            Pet anotherOwnersPet = new Pet
            {
                Name = "Luna",
                Species = "Cat",
                Description = "A lovely cat looking for a home.",
                Location = "Plovdiv",
                Status = PetStatus.Available,
                OwnerId = anotherOwner.Id,
                CreatedOn = now.AddDays(-5)
            };

            database.Context.Pets.AddRange(
                ownersPet, anotherOwnersPet);

            await database.Context.SaveChangesAsync();

            AdoptionRequest olderRequest = new AdoptionRequest
            {
                PetId = ownersPet.Id,
                ApplicantId = firstApplicant.Id,
                Message = "I would love to adopt Buddy.",
                Status = AdoptionRequestStatus.Pending,
                CreatedOn = now.AddDays(-3)
            };

            AdoptionRequest newerRequest = new AdoptionRequest
            {
                PetId = ownersPet.Id,
                ApplicantId = secondApplicant.Id,
                Message = "I would also love to adopt Buddy.",
                Status = AdoptionRequestStatus.Rejected,
                CreatedOn = now.AddDays(-1)
            };

            AdoptionRequest unrelatedRequest = new AdoptionRequest
            {
                PetId = anotherOwnersPet.Id,
                ApplicantId = firstApplicant.Id,
                Message = "I would love to adopt Luna.",
                Status = AdoptionRequestStatus.Pending,
                CreatedOn = now
            };

            database.Context.AdoptionRequests.AddRange(
                olderRequest,
                newerRequest,
                unrelatedRequest);

            await database.Context.SaveChangesAsync();

            AdoptionRequestService service = new AdoptionRequestService(database.Context);

            // Act
            ServiceResult<IReadOnlyCollection<AdoptionRequestDto>> result = await service.GetByPetOwnerAsync(
                owner.Id, ownersPet.Id);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);
            Assert.Equal(2, result.Data.Count);

            AdoptionRequestDto[] requests = result.Data.ToArray();

            // Newest request first
            Assert.Equal(newerRequest.Id, requests[0].Id);
            Assert.Equal("Buddy", requests[0].PetName);
            Assert.Equal("Dog", requests[0].PetSpecies);
            Assert.Equal(secondApplicant.Id, requests[0].ApplicantId);
            Assert.Equal("second@test.com", requests[0].ApplicantUserName);
            Assert.Equal(AdoptionRequestStatus.Rejected, requests[0].Status);

            // Older request second
            Assert.Equal(olderRequest.Id, requests[1].Id);
            Assert.Equal(firstApplicant.Id, requests[1].ApplicantId);
            Assert.Equal("first@test.com", requests[1].ApplicantUserName);
            Assert.Equal(AdoptionRequestStatus.Pending, requests[1].Status);

            // Requests for another owner's pet must be excluded
            Assert.DoesNotContain(
                requests,
                r => r.Id == unrelatedRequest.Id);
        }

        [Fact]
        public async Task GetByPetOwnerAsync_WhenUserIsNotPetOwner_ShouldReturnPetNotFound()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser owner = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "owner@test.com",
                Email = "owner@test.com"
            };

            ApplicationUser anotherUser = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "another@test.com",
                Email = "another@test.com"
            };

            ApplicationUser applicant = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "applicant@test.com",
                Email = "applicant@test.com"
            };

            database.Context.Users.AddRange(owner, anotherUser, applicant);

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
            ServiceResult<IReadOnlyCollection<AdoptionRequestDto>> result = await service.GetByPetOwnerAsync(anotherUser.Id, pet.Id);

            // Assert
            Assert.False(result.IsSuccess);

            Assert.Equal(
                ServiceErrorKeys.PetNotFound,
                result.ErrorKey);

            Assert.Null(result.Data);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task GetByPetOwnerAsync_WhenOwnerIdIsInvalid_ShouldReturnUserNotAuthenticated(string? invalidOwnerId)
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            AdoptionRequestService service = new AdoptionRequestService(database.Context);

            // Act
            ServiceResult<IReadOnlyCollection<AdoptionRequestDto>> result = await service.GetByPetOwnerAsync(invalidOwnerId!, 1);

            // Assert
            Assert.False(result.IsSuccess);

            Assert.Equal(
                ServiceErrorKeys.UserNotAuthenticated,
                result.ErrorKey);

            Assert.Null(result.Data);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-100)]
        public async Task GetByPetOwnerAsync_WhenPetIdIsInvalid_ShouldReturnInvalidPetId(int invalidPetId)
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            AdoptionRequestService service = new AdoptionRequestService(database.Context);

            string ownerId = Guid.NewGuid().ToString();

            // Act
            ServiceResult<IReadOnlyCollection<AdoptionRequestDto>> result = await service.GetByPetOwnerAsync(ownerId, invalidPetId);

            // Assert
            Assert.False(result.IsSuccess);

            Assert.Equal(
                ServiceErrorKeys.InvalidPetId,
                result.ErrorKey);

            Assert.Null(result.Data);
        }

        [Fact]
        public async Task ApproveAsync_WhenConcurrencyConflictOccurs_ShouldFailAndPreserveAdoptionState()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            int requestId;
            int petId;
            int otherRequestId;

            await using (ApplicationDbContext setupContext = database.CreateContext())
            {
                ApplicationUser owner = new()
                {
                    Id = "approval-concurrency-owner",
                    UserName = "approval-owner@test.com",
                    Email = "approval-owner@test.com"
                };

                ApplicationUser applicant1 = new()
                {
                    Id = "approval-concurrency-applicant-1",
                    UserName = "approval-applicant1@test.com",
                    Email = "approval-applicant1@test.com"
                };

                ApplicationUser applicant2 = new()
                {
                    Id = "approval-concurrency-applicant-2",
                    UserName = "approval-applicant2@test.com",
                    Email = "approval-applicant2@test.com"
                };

                setupContext.Users.AddRange(owner, applicant1, applicant2);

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

                AdoptionRequest request1 = new()
                {
                    PetId = pet.Id,
                    ApplicantId = applicant1.Id,
                    Message = "I would love to adopt Luna.",
                    Status = AdoptionRequestStatus.Pending,
                    CreatedOn = DateTime.UtcNow
                };

                AdoptionRequest request2 = new()
                {
                    PetId = pet.Id,
                    ApplicantId = applicant2.Id,
                    Message = "I would also love to adopt Luna.",
                    Status = AdoptionRequestStatus.Pending,
                    CreatedOn = DateTime.UtcNow
                };

                setupContext.AdoptionRequests.AddRange(request1, request2);

                await setupContext.SaveChangesAsync();

                petId = pet.Id;
                requestId = request1.Id;
                otherRequestId = request2.Id;
            }

            PetStatusConflictInterceptor interceptor = new();

            await using ApplicationDbContext conflictContext = database.CreateContextWithInterceptor(interceptor);

            AdoptionRequestService service = new AdoptionRequestService(conflictContext);

            // Act
            ServiceResult result = await service.ApproveAsync(requestId, "approval-concurrency-owner");

            // Assert
            Assert.False(result.IsSuccess);

            Assert.Equal(ServiceErrorKeys.ConcurrencyConflict, result.ErrorKey);

            // Verify that no adoption changes were persisted.
            await using ApplicationDbContext verificationContext = database.CreateContext();

            Pet savedPet = await verificationContext.Pets
                .SingleAsync(p => p.Id == petId);

            AdoptionRequest savedRequest1 = await verificationContext.AdoptionRequests
                    .SingleAsync(r => r.Id == requestId);

            AdoptionRequest savedRequest2 = await verificationContext.AdoptionRequests
                    .SingleAsync(r => r.Id == otherRequestId);

            Assert.Equal(PetStatus.Available, savedPet.Status);

            Assert.Equal(AdoptionRequestStatus.Pending, savedRequest1.Status);

            Assert.Equal(AdoptionRequestStatus.Pending, savedRequest2.Status);
        }

        [Fact]
        public async Task CreateAsync_WhenConcurrentDuplicateIsInserted_ShouldReturnDuplicateRequest()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            int petId;
            const string applicantId = "concurrent-duplicate-applicant";

            await using (ApplicationDbContext setupContext = database.CreateContext())
            {
                ApplicationUser owner = new()
                {
                    Id = "concurrent-duplicate-owner",
                    UserName = "duplicate-owner@test.com",
                    Email = "duplicate-owner@test.com"
                };

                ApplicationUser applicant = new()
                {
                    Id = applicantId,
                    UserName = "duplicate-applicant@test.com",
                    Email = "duplicate-applicant@test.com"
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

                petId = pet.Id;
            }

            CompetingAdoptionRequestInterceptor interceptor = new(petId, applicantId);

            await using var testContext = database.CreateContextWithInterceptor(interceptor);

            AdoptionRequestService service = new AdoptionRequestService(testContext);

            CreateAdoptionRequestDto dto = new()
            {
                PetId = petId,
                Message = "I would love to adopt Luna."
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, applicantId);

            // Assert
            Assert.False(result.IsSuccess);

            Assert.Equal(ServiceErrorKeys.DuplicateRequest, result.ErrorKey);

            // Verify the competing request was saved.
            await using ApplicationDbContext verificationContext = database.CreateContext();

            List<AdoptionRequest> savedRequests = await verificationContext.AdoptionRequests
                    .AsNoTracking()
                    .Where(r =>
                        r.PetId == petId &&
                        r.ApplicantId == applicantId &&
                        r.Status == AdoptionRequestStatus.Pending)
                    .ToListAsync();

            Assert.Single(savedRequests);

            Assert.Equal("Competing adoption request.", savedRequests[0].Message);

            // The failed insertion must not remain tracked.
            Assert.DoesNotContain(
                testContext.ChangeTracker.Entries<AdoptionRequest>(),
                entry => entry.State == EntityState.Added);
        }

        [Fact]
        public async Task CreateAsync_WhenUsingAccountPhone_ShouldStoreSavedPhoneAndIgnoreSubmittedPhone()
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
                Email = "applicant@test.com",
                PhoneNumber = "+359888123456"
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

            AdoptionRequestService service = new AdoptionRequestService(database.Context);

            CreateAdoptionRequestDto dto = new CreateAdoptionRequestDto
            {
                PetId = pet.Id,
                Message = "I would love to adopt Buddy.",
                UseAccountPhoneNumber = true,

                // Simulates a manipulated form submission.
                ContactPhoneNumber = "+359999999999"
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, applicant.Id);

            // Assert
            Assert.True(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            AdoptionRequest savedRequest = await verificationContext.AdoptionRequests
                    .SingleAsync();

            Assert.Equal(applicant.PhoneNumber,
                savedRequest.ContactPhoneNumber);

            Assert.NotEqual(dto.ContactPhoneNumber, savedRequest.ContactPhoneNumber);
        }

        [Fact]
        public async Task CreateAsync_WhenUsingDifferentPhone_ShouldStoreProvidedPhone()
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
                Email = "applicant@test.com",
                PhoneNumber = "+359888123456"
            };

            database.Context.Users.AddRange(owner, applicant);

            Pet pet = new Pet
            {
                Name = "Luna",
                Species = "Cat",
                Description = "A friendly cat looking for a family.",
                Location = "Varna",
                Status = PetStatus.Available,
                OwnerId = owner.Id,
                CreatedOn = DateTime.UtcNow
            };

            database.Context.Pets.Add(pet);
            await database.Context.SaveChangesAsync();

            AdoptionRequestService service = new AdoptionRequestService(database.Context);

            const string alternativePhone = "+359899654321";

            CreateAdoptionRequestDto dto = new CreateAdoptionRequestDto
            {
                PetId = pet.Id,
                Message = "I would love to adopt Luna.",
                UseAccountPhoneNumber = false,
                ContactPhoneNumber = alternativePhone
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, applicant.Id);

            // Assert
            Assert.True(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            AdoptionRequest savedRequest = await verificationContext.AdoptionRequests
                    .SingleAsync();

            Assert.Equal(alternativePhone, savedRequest.ContactPhoneNumber);

            Assert.NotEqual(applicant.PhoneNumber, savedRequest.ContactPhoneNumber);
        }

        [Fact]
        public async Task CreateAsync_WhenPhoneNotProvided_ShouldStoreNullEvenIfAccountHasPhone()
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
                Email = "applicant@test.com",
                PhoneNumber = "+359888123456"
            };

            database.Context.Users.AddRange(owner, applicant);

            Pet pet = new Pet
            {
                Name = "Max",
                Species = "Dog",
                Description = "A friendly dog looking for a family.",
                Location = "Plovdiv",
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
                Message = "I would love to adopt Max.",
                UseAccountPhoneNumber = false,
                ContactPhoneNumber = null
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, applicant.Id);

            // Assert
            Assert.True(result.IsSuccess);

            using ApplicationDbContext verificationContext = database.CreateContext();

            AdoptionRequest savedRequest = await verificationContext.AdoptionRequests
                    .SingleAsync();

            Assert.Null(savedRequest.ContactPhoneNumber);

            ApplicationUser savedApplicant = await verificationContext.Users
                    .SingleAsync(u => u.Id == applicant.Id);

            Assert.Equal("+359888123456", savedApplicant.PhoneNumber);
        }

        [Fact]
        public async Task CreateAsync_WhenAccountPhoneRequestedButMissing_ShouldReturnValidationFailure()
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
                Email = "applicant@test.com",
                PhoneNumber = null
            };

            database.Context.Users.AddRange(owner, applicant);

            Pet pet = new Pet
            {
                Name = "Bella",
                Species = "Dog",
                Description = "A friendly dog looking for a family.",
                Location = "Varna",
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
                Message = "I would love to adopt Bella.",
                UseAccountPhoneNumber = true,
                ContactPhoneNumber = null
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, applicant.Id);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Equal(ServiceErrorKeys.ValidationFailed, result.ErrorKey);

            Assert.Contains("does not have a saved phone number", result.ErrorMessage ?? string.Empty);

            using ApplicationDbContext verificationContext = database.CreateContext();

            Assert.False(await verificationContext.AdoptionRequests.AnyAsync());
        }

        [Fact]
        public async Task CreateAsync_WhenContactPhoneIsInvalid_ShouldReturnValidationFailure()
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
                Name = "Rocky",
                Species = "Dog",
                Description = "A friendly dog looking for a family.",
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
                Message = "I would love to adopt Rocky.",
                UseAccountPhoneNumber = false,
                ContactPhoneNumber = "not-a-phone"
            };

            // Act
            ServiceResult<int> result = await service.CreateAsync(dto, applicant.Id);

            // Assert
            Assert.False(result.IsSuccess);

            Assert.Equal(ServiceErrorKeys.ValidationFailed, result.ErrorKey);

            Assert.Contains("valid contact phone number", result.ErrorMessage ?? string.Empty);

            using ApplicationDbContext verificationContext = database.CreateContext();

            Assert.False(await verificationContext.AdoptionRequests.AnyAsync());
        }

        [Fact]
        public async Task GetRequests_ShouldExposeContactPhoneOnlyToAuthorizedUsers()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            ApplicationUser owner = new()
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "owner@test.com",
                Email = "owner@test.com"
            };

            ApplicationUser applicant = new()
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "applicant@test.com",
                Email = "applicant@test.com",
                PhoneNumber = "+359899999999"
            };

            ApplicationUser unrelatedUser = new()
            {
                Id = Guid.NewGuid().ToString(),
                UserName = "unrelated@test.com",
                Email = "unrelated@test.com"
            };

            database.Context.Users.AddRange(
                owner, applicant, unrelatedUser);

            Pet pet = new()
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

            const string sharedPhone = "+359888123456";

            database.Context.AdoptionRequests.Add(new AdoptionRequest
            {
                PetId = pet.Id,
                ApplicantId = applicant.Id,
                Message = "I would love to adopt Buddy.",
                ContactPhoneNumber = sharedPhone,
                Status = AdoptionRequestStatus.Pending
            });

            await database.Context.SaveChangesAsync();

            using ApplicationDbContext verificationContext = database.CreateContext();

            AdoptionRequestService service = new AdoptionRequestService(verificationContext);

            // Act: Pet owner views requests for their pet.
            ServiceResult<IReadOnlyCollection<AdoptionRequestDto>> ownerResult = await service.GetByPetOwnerAsync(owner.Id, pet.Id);

            // Assert: Owner sees the submitted phone number.
            Assert.True(ownerResult.IsSuccess);
            Assert.NotNull(ownerResult.Data);

            AdoptionRequestDto ownerRequest = Assert.Single(ownerResult.Data);

            Assert.Equal(sharedPhone, ownerRequest.ContactPhoneNumber);

            // Act: Applicant views their own requests.
            ServiceResult<IReadOnlyCollection<AdoptionRequestDto>> applicantResult = await service.GetByApplicantAsync(applicant.Id);

            // Assert: Applicant sees the same submitted number.
            Assert.True(applicantResult.IsSuccess);
            Assert.NotNull(applicantResult.Data);

            AdoptionRequestDto applicantRequest = Assert.Single(applicantResult.Data);

            Assert.Equal(sharedPhone, applicantRequest.ContactPhoneNumber);

            // The stored contact number is not automatically
            // replaced with the applicant's account phone.
            Assert.NotEqual(applicant.PhoneNumber, applicantRequest.ContactPhoneNumber);

            // Act: Unrelated user attempts to access
            // the owner's pet requests.
            ServiceResult<IReadOnlyCollection<AdoptionRequestDto>> unauthorizedOwnerResult = await service.GetByPetOwnerAsync(unrelatedUser.Id, pet.Id);

            // Assert: Access is denied at the service layer.
            Assert.False(unauthorizedOwnerResult.IsSuccess);

            Assert.Equal(ServiceErrorKeys.PetNotFound, unauthorizedOwnerResult.ErrorKey);

            // Act: Unrelated user views their own request list.
            ServiceResult<IReadOnlyCollection<AdoptionRequestDto>> unrelatedApplicantResult = await service.GetByApplicantAsync(unrelatedUser.Id);

            // Assert: Other applicants' requests are not exposed.
            Assert.True(unrelatedApplicantResult.IsSuccess);
            Assert.NotNull(unrelatedApplicantResult.Data);
            Assert.Empty(unrelatedApplicantResult.Data);
        }

    }
}