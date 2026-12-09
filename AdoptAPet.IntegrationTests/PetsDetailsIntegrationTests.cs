namespace AdoptAPet.IntegrationTests
{
    using Microsoft.AspNetCore.Mvc.Testing;
    using Microsoft.Extensions.DependencyInjection;
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Text;

    using Data;
    using Data.Models;
    using Data.Models.Enums;

    using Helpers;
    public class PetsDetailsIntegrationTests
    {

        [Fact]
        public async Task Details_WhenPetIsHiddenAndUserIsAnonymous_ShouldReturn404()
        {
            // Arrange
            using CustomWebApplicationFactory factory = new();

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
                    Id = "hidden-pet-owner",
                    UserName = "hidden-pet-owner@test.com",
                    Email = "hidden-pet-owner@test.com"
                };

                context.Users.Add(owner);

                Pet pet = new()
                {
                    Name = "LunaHiddenTest",
                    Species = "Cat",
                    Description = "A hidden pet listing.",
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
            using HttpResponseMessage response = await client.GetAsync($"/Pets/Details/{petId}");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task Details_WhenPetIsHiddenAndUserIsNotOwner_ShouldReturn404()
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
                    Id = "different-hidden-pet-owner",
                    UserName = "different-owner@test.com",
                    Email = "different-owner@test.com"
                };

                context.Users.Add(owner);

                Pet pet = new()
                {
                    Name = "BellaHiddenRegularUserTest",
                    Species = "Dog",
                    Description = "A hidden pet listing.",
                    Location = "Sofia",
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
            using HttpResponseMessage response =await client.GetAsync($"/Pets/Details/{petId}");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task Details_WhenPetIsHiddenAndUserIsOwner_ShouldReturn200()
        {
            // Arrange
            using AuthenticatedWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            const string authenticatedUserId = "integration-test-user";

            int petId;

            using (IServiceScope scope = factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new()
                {
                    Id = authenticatedUserId,
                    UserName = "hidden-owner@test.com",
                    Email = "hidden-owner@test.com"
                };

                context.Users.Add(owner);

                Pet pet = new()
                {
                    Name = "LunaHiddenOwnerTest",
                    Species = "Cat",
                    Description = "A hidden listing owned by the user.",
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
            using HttpResponseMessage response = await client.GetAsync($"/Pets/Details/{petId}");

            string html = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            Assert.Contains("LunaHiddenOwnerTest", html);
        }

        [Fact]
        public async Task Details_WhenPetIsHiddenAndUserIsAdministrator_ShouldReturn200()
        {
            // Arrange
            using AdminWebApplicationFactory factory = new();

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
                    Id = "hidden-pet-admin-test-owner",
                    UserName = "hidden-admin-owner@test.com",
                    Email = "hidden-admin-owner@test.com"
                };

                context.Users.Add(owner);

                Pet pet = new()
                {
                    Name = "MaxHiddenAdminTest",
                    Species = "Dog",
                    Description = "A hidden listing visible to administrators.",
                    Location = "Plovdiv",
                    Gender = PetGender.Male,
                    Status = PetStatus.Hidden,
                    OwnerId = owner.Id,
                    CreatedOn = DateTime.UtcNow
                };

                context.Pets.Add(pet);
                await context.SaveChangesAsync();

                petId = pet.Id;
            }

            // Act
            using HttpResponseMessage response = await client.GetAsync($"/Pets/Details/{petId}");

            string html = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            Assert.Contains("MaxHiddenAdminTest", html);
        }

        [Fact]
        public async Task Details_WhenHiddenPetBelongsToUser_ShouldNotDisplayEditOrDeleteLinks()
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
                    UserName = "hidden-ui-owner@test.com",
                    Email = "hidden-ui-owner@test.com"
                };

                context.Users.Add(owner);

                Pet pet = new()
                {
                    Name = "LunaHiddenUiTest",
                    Species = "Cat",
                    Description = "A listing under moderation.",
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
            using HttpResponseMessage response = await client.GetAsync($"/Pets/Details/{petId}");

            string html = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            Assert.Contains("LunaHiddenUiTest", html);

            Assert.Contains("This listing has been hidden by an administrator.", html);

            Assert.Contains("View adoption requests", html);

            Assert.DoesNotContain("Edit listing", html);

            Assert.DoesNotContain("Delete listing", html);
        }
    }
}