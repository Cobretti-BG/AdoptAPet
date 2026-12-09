namespace AdoptAPet.IntegrationTests
{
    using AdoptAPet.Services.Common.Contracts;
    using AdoptAPet.Services.Common.Results;
    using Data;
    using Data.Models;
    using Data.Models.Enums;
    using Helpers;
    using Microsoft.AspNetCore.Mvc.Testing;
    using Microsoft.Extensions.DependencyInjection;
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Text;
    using System.Text.RegularExpressions;

    public class PetsDeleteIntegrationTests
    {
        [Fact]
        public async Task Delete_WhenPetIsHiddenAndUserIsOwner_ShouldRedirectToDetails()
        {
            // Arrange
            using AuthenticatedWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            int petId;

            using (IServiceScope scope = factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                // Must match ClaimTypes.NameIdentifier in TestAuthHandler.
                ApplicationUser owner = new()
                {
                    Id = "integration-test-user",
                    UserName = "hidden-delete-owner@test.com",
                    Email = "hidden-delete-owner@test.com"
                };

                context.Users.Add(owner);

                Pet pet = new()
                {
                    Name = "LunaHiddenDeleteTest",
                    Species = "Cat",
                    Description = "A listing hidden by an administrator.",
                    Location = "Varna",
                    Gender = PetGender.Female,
                    Status = PetStatus.Hidden,
                    OwnerId = owner.Id,
                    CreatedOn = DateTime.UtcNow
                };

                context.Pets.Add(pet);
                await context.SaveChangesAsync();

                petId = pet.Id;
            }

            // Act
            using HttpResponseMessage response = await client.GetAsync($"/Pets/Delete/{petId}");

            // Assert
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            Assert.Contains($"/Pets/Details/{petId}", response.Headers.Location?.ToString(), StringComparison.OrdinalIgnoreCase);

            // Verify that the pet was not deleted.
            using IServiceScope verificationScope = factory.Services.CreateScope();

            ApplicationDbContext verificationContext = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            Pet? savedPet = await verificationContext.Pets.FindAsync(petId);

            Assert.NotNull(savedPet);
            Assert.Equal(PetStatus.Hidden, savedPet.Status);
        }

        [Fact]
        public async Task DeleteConfirmed_WhenPetIsHiddenAfterFormWasOpened_ShouldNotDeletePet()
        {
            // Arrange
            using AuthenticatedWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            int petId;

            using (IServiceScope scope = factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new()
                {
                    Id = "integration-test-user",
                    UserName = "delete-race-owner@test.com",
                    Email = "delete-race-owner@test.com"
                };

                context.Users.Add(owner);

                Pet pet = new()
                {
                    Name = "MaxDeleteRaceTest",
                    Species = "Dog",
                    Description = "A friendly dog.",
                    Location = "Sofia",
                    Gender = PetGender.Male,
                    Status = PetStatus.Available,
                    OwnerId = owner.Id,
                    CreatedOn = DateTime.UtcNow
                };

                context.Pets.Add(pet);
                await context.SaveChangesAsync();

                petId = pet.Id;
            }

            // Step 1: The owner opens the Delete confirmation page.
            using HttpResponseMessage deletePageResponse = await client.GetAsync($"/Pets/Delete/{petId}");

            Assert.Equal(HttpStatusCode.OK, deletePageResponse.StatusCode);

            string html = await deletePageResponse.Content.ReadAsStringAsync();

            Match tokenMatch = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

            Assert.True(tokenMatch.Success, "The Delete form should contain an anti-forgery token.");

            string antiforgeryToken = WebUtility.HtmlDecode(tokenMatch.Groups[1].Value);

            // Step 2: An administrator hides the pet before submission.
            using (IServiceScope scope = factory.Services.CreateScope())
            {
                IPetModerationService moderationService = scope.ServiceProvider
                    .GetRequiredService<IPetModerationService>();

                ServiceResult moderationResult = await moderationService.HideAsync(petId);

                Assert.True(moderationResult.IsSuccess);
            }

            // Step 3: The owner submits the previously opened form.
            using FormUrlEncodedContent formContent = new(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = antiforgeryToken
                });

            using HttpResponseMessage response = await client.PostAsync($"/Pets/DeleteConfirmed/{petId}", formContent);

            // Assert: The operation is rejected.
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            Assert.Contains($"/Pets/Details/{petId}", response.Headers.Location?.ToString(), StringComparison.OrdinalIgnoreCase);

            // Verify that the pet remains in the database.
            using IServiceScope verificationScope = factory.Services.CreateScope();

            ApplicationDbContext verificationContext = verificationScope
                .ServiceProvider.GetRequiredService<ApplicationDbContext>();

            Pet? savedPet = await verificationContext.Pets.FindAsync(petId);

            Assert.NotNull(savedPet);
            Assert.Equal(PetStatus.Hidden, savedPet.Status);
        }
    }
}