
namespace AdoptAPet.IntegrationTests.Controllers
{
    using System.Net;

    using Microsoft.AspNetCore.Mvc.Testing;
    using Microsoft.Extensions.DependencyInjection;

    using Data;
    using Data.Models;
    using Data.Models.Enums;

    using Helpers;
    public class PublicPetsFilteringIntegrationTests
    {
        [Fact]
        public async Task Index_WithLocationAndGenderFilters_ShouldReturnOnlyAvailableMatchingPets()
        {
            // Arrange
            using CustomWebApplicationFactory factory = new();

            using (IServiceScope scope = factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new ApplicationUser
                {
                    Id = "public-filter-owner",
                    UserName = "public-filter@example.com",
                    Email = "public-filter@example.com"
                };

                context.Users.Add(owner);

                context.Pets.AddRange(
                    new Pet
                    {
                        Name = "LunaPublicTest",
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
                        Name = "MaxPublicTest",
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
                        Name = "BellaPublicTest",
                        Species = "Cat",
                        Gender = PetGender.Female,
                        Status = PetStatus.Adopted,
                        Location = "Varna",
                        Description = "An adopted cat.",
                        OwnerId = owner.Id,
                        CreatedOn = DateTime.UtcNow
                    },
                    new Pet
                    {
                        Name = "MiaPublicTest",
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
                    "/Pets?Location=Varna&Gender=Female&Status=Adopted");

            string html = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            Assert.Contains("LunaPublicTest", html);

            Assert.DoesNotContain("MaxPublicTest", html);
            Assert.DoesNotContain("BellaPublicTest", html);
            Assert.DoesNotContain("MiaPublicTest", html);
        }


        [Fact]
        public async Task Index_WithPagination_ShouldDisplayNinePetsPerPage()
        {
            // Arrange
            using CustomWebApplicationFactory factory = new();

            using (IServiceScope scope = factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new ApplicationUser
                {
                    Id = "public-pagination-owner",
                    UserName = "public-pagination@example.com",
                    Email = "public-pagination@example.com"
                };

                context.Users.Add(owner);

                DateTime baseDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

                for (int i = 1; i <= 12; i++)
                {
                    context.Pets.Add(new Pet
                    {
                        Name = $"PublicPagePet{i:D2}",
                        Species = "Dog",
                        Description = "A friendly dog.",
                        Location = "Varna",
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
                    "/Pets?SearchTerm=PublicPagePet&PageNumber=2&PageSize=20");

            string html = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            // Page size must remain 9, despite PageSize=20 in the URL.
            // Page 1: pets 12 through 04
            // Page 2: pets 03 through 01

            Assert.Contains("PublicPagePet03", html);
            Assert.Contains("PublicPagePet02", html);
            Assert.Contains("PublicPagePet01", html);

            Assert.DoesNotContain("PublicPagePet12", html);
            Assert.DoesNotContain("PublicPagePet04", html);
        }

    }
}
