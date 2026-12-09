
namespace AdoptAPet.IntegrationTests.Areas.Admin
{
    using System.Net;

    using Microsoft.AspNetCore.Mvc.Testing;
    using Microsoft.Extensions.DependencyInjection;

    using Data;
    using Data.Models;
    using Data.Models.Enums;
    using IntegrationTests.Helpers;
    public class AdminPetsFilteringIntegrationTests
    {
        [Fact]
        public async Task Index_WithLocationAndGenderFilters_ShouldDisplayOnlyMatchingPets()
        {
            // Arrange
            using AdminWebApplicationFactory factory = new();

            // Seed the isolated SQLite test database.
            using (IServiceScope scope = factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new ApplicationUser
                {
                    Id = "admin-filter-test-owner",
                    UserName = "filter-test@example.com",
                    Email = "filter-test@example.com"
                };

                context.Users.Add(owner);

                context.Pets.AddRange(
                    new Pet
                    {
                        Name = "LunaFilterTest",
                        Species = "Cat",
                        Gender = PetGender.Female,
                        Status = PetStatus.Available,
                        Location = "Varna",
                        Description = "A friendly cat.",
                        OwnerId = owner.Id,
                        CreatedOn = DateTime.UtcNow
                    },
                    new Pet
                    {
                        Name = "MaxFilterTest",
                        Species = "Dog",
                        Gender = PetGender.Male,
                        Status = PetStatus.Available,
                        Location = "Varna",
                        Description = "A friendly dog.",
                        OwnerId = owner.Id,
                        CreatedOn = DateTime.UtcNow
                    },
                    new Pet
                    {
                        Name = "BellaFilterTest",
                        Species = "Cat",
                        Gender = PetGender.Female,
                        Status = PetStatus.Available,
                        Location = "Sofia",
                        Description = "A friendly cat.",
                        OwnerId = owner.Id,
                        CreatedOn = DateTime.UtcNow
                    });

                await context.SaveChangesAsync();
            }

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            using HttpResponseMessage response = await client.GetAsync(
                    "/Admin/Pets?Location=Varna&Gender=Female");

            string html = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            Assert.Contains("LunaFilterTest", html);

            Assert.DoesNotContain("MaxFilterTest", html);
            Assert.DoesNotContain("BellaFilterTest", html);
        }

        [Fact]
        public async Task Index_WithPagination_ShouldDisplayOnlyRequestedPage()
        {
            // Arrange
            using AdminWebApplicationFactory factory = new();

            using (IServiceScope scope = factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new ApplicationUser
                {
                    Id = "pagination-integration-owner",
                    UserName = "pagination-integration@test.com",
                    Email = "pagination-integration@test.com"
                };

                context.Users.Add(owner);

                DateTime baseDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

                for (int i = 1; i <= 5; i++)
                {
                    context.Pets.Add(new Pet
                    {
                        Name = $"PaginationPet{i}",
                        Species = "Dog",
                        Description = "A friendly dog.",
                        Location = "Sofia",
                        Gender = PetGender.Male,
                        Status = PetStatus.Available,
                        OwnerId = owner.Id,
                        CreatedOn = baseDate.AddDays(i)
                    });
                }

                await context.SaveChangesAsync();
            }

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            using HttpResponseMessage response = await client.GetAsync(
                    "/Admin/Pets?SearchTerm=PaginationPet&PageNumber=2&PageSize=2");

            string html = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            // Ordered newest first:
            // Page 1: PaginationPet5, PaginationPet4
            // Page 2: PaginationPet3, PaginationPet2
            // Page 3: PaginationPet1

            Assert.Contains("PaginationPet3", html);
            Assert.Contains("PaginationPet2", html);

            Assert.DoesNotContain("PaginationPet5", html);
            Assert.DoesNotContain("PaginationPet4", html);
            Assert.DoesNotContain("PaginationPet1", html);
        }

        [Fact]
        public async Task Details_WhenPetExists_ShouldDisplayPetInformation()
        {
            // Arrange
            using AdminWebApplicationFactory factory = new();

            // Initialize the test host and its SQLite database.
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

                ApplicationUser owner = new ApplicationUser
                {
                    Id = "admin-details-test-owner",
                    UserName = "admin-details@test.com",
                    Email = "admin-details@test.com"
                };

                context.Users.Add(owner);

                Pet pet = new Pet
                {
                    Name = "LunaAdminDetailsTest",
                    Species = "Cat",
                    Breed = "British Shorthair",
                    Description = "A friendly cat looking for a home.",
                    Location = "Varna",
                    Gender = PetGender.Female,
                    Status = PetStatus.Adopted,
                    OwnerId = owner.Id,
                    CreatedOn = DateTime.UtcNow
                };

                context.Pets.Add(pet);

                await context.SaveChangesAsync();

                petId = pet.Id;
            }

            // Act
            using HttpResponseMessage response = await client.GetAsync($"/Admin/Pets/Details/{petId}");

            string html = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            Assert.Contains("LunaAdminDetailsTest", html);
            Assert.Contains("British Shorthair", html);
            Assert.Contains("Varna", html);
            Assert.Contains("Adopted", html);
        }
    }
}