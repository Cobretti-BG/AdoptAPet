namespace AdoptAPet.Services.Core.Tests
{
    using Microsoft.EntityFrameworkCore;

    using Data.Models;
    using Data.Models.Enums;

    using Helpers;
    public class PetConcurrencyTests
    {
        [Fact]
        public async Task PetStatus_WhenChangedByAnotherContext_ShouldThrowConcurrencyException()
        {
            // Arrange
            using TestDatabaseHelper database = new TestDatabaseHelper();

            int petId;

            await using (var setupContext = database.CreateContext())
            {
                ApplicationUser owner = new()
                {
                    Id = "concurrency-test-owner",
                    UserName = "concurrency-owner@test.com",
                    Email = "concurrency-owner@test.com"
                };

                setupContext.Users.Add(owner);

                Pet pet = new()
                {
                    Name = "Luna",
                    Species = "Cat",
                    Description = "A friendly cat.",
                    Location = "Varna",
                    OwnerId = owner.Id,
                    Status = PetStatus.Available,
                    CreatedOn = DateTime.UtcNow
                };

                setupContext.Pets.Add(pet);
                await setupContext.SaveChangesAsync();

                petId = pet.Id;
            }

            // Both contexts load the same original status.
            await using var firstContext = database.CreateContext();
            await using var secondContext = database.CreateContext();

            Pet firstPet = await firstContext.Pets
                .SingleAsync(p => p.Id == petId);

            Pet secondPet = await secondContext.Pets
                .SingleAsync(p => p.Id == petId);

            Assert.Equal(PetStatus.Available, firstPet.Status);
            Assert.Equal(PetStatus.Available, secondPet.Status);

            // Act: The first context saves a status change.
            firstPet.Status = PetStatus.Hidden;
            await firstContext.SaveChangesAsync();

            // The second context still has the original Available status.
            secondPet.Status = PetStatus.Adopted;

            // Assert: EF Core detects the stale update.
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
                () => secondContext.SaveChangesAsync());

            // Verify that the first successful update was preserved.
            await using var verificationContext = database.CreateContext();

            Pet savedPet = await verificationContext.Pets
                .SingleAsync(p => p.Id == petId);

            Assert.Equal(PetStatus.Hidden, savedPet.Status);
        }
    }
}
