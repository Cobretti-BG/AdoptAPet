namespace AdoptAPet.IntegrationTests.Controllers
{
    using AdoptAPet.Data;
    using AdoptAPet.Data.Models;
    using AdoptAPet.Data.Models.Enums;
    using IntegrationTests.Helpers;
    using Microsoft.AspNetCore.Mvc.Testing;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;
    using System.Net;
    using System.Text.RegularExpressions;

    public class FavoritesControllerIntegrationTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory factory;

        public FavoritesControllerIntegrationTests(CustomWebApplicationFactory factory)
        {
            this.factory = factory;
        }

        [Fact]
        public async Task MyFavoritesGet_WhenAnonymous_ShouldRedirectToLogin()
        {
            // Arrange
            using HttpClient client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            HttpResponseMessage response = await client.GetAsync("/Favorites/MyFavorites");

            // Assert
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            Assert.NotNull(response.Headers.Location);

            Assert.Contains("/Identity/Account/Login", response.Headers.Location.ToString());
        }

        [Fact]
        public async Task MyFavoritesGet_WhenAuthenticated_ShouldReturnSuccess()
        {
            // Arrange
            using AuthenticatedWebApplicationFactory authenticatedFactory = new AuthenticatedWebApplicationFactory();

            // Create the user expected by TestAuthHandler.
            using (IServiceScope scope = authenticatedFactory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                context.Users.Add(new ApplicationUser
                {
                    Id = "integration-test-user",
                    UserName = "integration-test-user@example.com",
                    Email = "integration-test-user@example.com"
                });
                await context.SaveChangesAsync();
            }

            using HttpClient client = authenticatedFactory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            HttpResponseMessage response = await client.GetAsync("/Favorites/MyFavorites");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            string html = await response.Content.ReadAsStringAsync();

            Assert.Contains("My Favorites", html);
            Assert.Contains("No favorite pets yet", html);
        }

        [Fact]
        public async Task MyFavoritesGet_WithSavedPet_ShouldDisplayPet()
        {
            // Arrange
            using AuthenticatedWebApplicationFactory authenticatedFactory = new AuthenticatedWebApplicationFactory();

            using (IServiceScope scope = authenticatedFactory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new ApplicationUser
                {
                    Id = Guid.NewGuid().ToString(),
                    UserName = "owner@test.com",
                    Email = "owner@test.com"
                };

                ApplicationUser user = new ApplicationUser
                {
                    Id = "integration-test-user",
                    UserName = "integration-test-user@example.com",
                    Email = "integration-test-user@example.com"
                };

                context.Users.AddRange(owner, user);

                Pet pet = new Pet
                {
                    Name = "Buddy",
                    Species = "Dog",
                    Description = "A friendly dog looking for a home.",
                    Location = "Sofia",
                    Status = PetStatus.Available,
                    OwnerId = owner.Id
                };

                context.Pets.Add(pet);
                await context.SaveChangesAsync();

                context.PetFavorites.Add(new PetFavorite
                {
                    UserId = user.Id,
                    PetId = pet.Id
                });

                await context.SaveChangesAsync();
            }

            using HttpClient client = authenticatedFactory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            HttpResponseMessage response = await client.GetAsync("/Favorites/MyFavorites");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            string html = await response.Content.ReadAsStringAsync();

            Assert.Contains("Buddy", html);
            Assert.Contains("Dog", html);
            Assert.Contains("Sofia", html);
            Assert.Contains("Remove from Favorites", html);

            Assert.DoesNotContain("No favorite pets yet", html);
        }

        [Fact]
        public async Task AddPost_WithValidPet_ShouldSaveFavoriteAndRedirectToDetails()
        {
            // Arrange
            using AuthenticatedWebApplicationFactory authenticatedFactory = new AuthenticatedWebApplicationFactory();

            using HttpClient client = authenticatedFactory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            int petId;

            using (IServiceScope scope = authenticatedFactory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new ApplicationUser
                {
                    Id = Guid.NewGuid().ToString(),
                    UserName = "favorite-owner@test.com",
                    Email = "favorite-owner@test.com"
                };

                ApplicationUser user = new ApplicationUser
                {
                    Id = "integration-test-user",
                    UserName = "integration-test-user@example.com",
                    Email = "integration-test-user@example.com"
                };

                context.Users.AddRange(owner, user);

                Pet pet = new Pet
                {
                    Name = "Buddy",
                    Species = "Dog",
                    Description = "A friendly dog looking for a home.",
                    Location = "Sofia",
                    Status = PetStatus.Available,
                    OwnerId = owner.Id
                };

                context.Pets.Add(pet);

                await context.SaveChangesAsync();

                petId = pet.Id;
            }

            // Step 1: Open Pet Details to obtain the anti-forgery token.
            using HttpResponseMessage detailsResponse = await client.GetAsync($"/Pets/Details/{petId}");

            Assert.Equal(HttpStatusCode.OK, detailsResponse.StatusCode);

            string html = await detailsResponse.Content.ReadAsStringAsync();

            Match tokenMatch = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

            Assert.True(tokenMatch.Success, "The Add to Favorites form should contain an anti-forgery token.");

            string antiforgeryToken = WebUtility.HtmlDecode(tokenMatch.Groups[1].Value);

            // Step 2: Submit Add to Favorites.
            using FormUrlEncodedContent formContent = new(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = antiforgeryToken,
                    ["petId"] = petId.ToString()
                });

            using HttpResponseMessage response = await client.PostAsync("/Favorites/Add", formContent);

            // Assert: Redirect to Pet Details.
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            Assert.NotNull(response.Headers.Location);

            Assert.Contains($"/Pets/Details/{petId}", response.Headers.Location.ToString(), StringComparison.OrdinalIgnoreCase);

            // Step 3: Verify the favorite was persisted.
            using IServiceScope verificationScope = authenticatedFactory.Services.CreateScope();

            ApplicationDbContext verificationContext = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            bool favoriteExists = await verificationContext.PetFavorites
                .AsNoTracking()
                .AnyAsync(f => f.UserId == "integration-test-user" && f.PetId == petId);

            Assert.True(favoriteExists);
        }

        [Fact]
        public async Task RemovePost_WithExistingFavorite_ShouldDeleteFavoriteAndRedirect()
        {
            // Arrange
            using AuthenticatedWebApplicationFactory authenticatedFactory = new AuthenticatedWebApplicationFactory();

            using HttpClient client = authenticatedFactory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            int petId;

            using (IServiceScope scope = authenticatedFactory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new ApplicationUser
                {
                    Id = Guid.NewGuid().ToString(),
                    UserName = "favorite-owner@test.com",
                    Email = "favorite-owner@test.com"
                };

                ApplicationUser user = new ApplicationUser
                {
                    Id = "integration-test-user",
                    UserName = "integration-test-user@example.com",
                    Email = "integration-test-user@example.com"
                };

                context.Users.AddRange(owner, user);

                Pet pet = new Pet
                {
                    Name = "Buddy",
                    Species = "Dog",
                    Description = "A friendly dog looking for a home.",
                    Location = "Sofia",
                    Status = PetStatus.Available,
                    OwnerId = owner.Id
                };

                context.Pets.Add(pet);
                await context.SaveChangesAsync();

                petId = pet.Id;

                context.PetFavorites.Add(new PetFavorite
                {
                    UserId = user.Id,
                    PetId = petId
                });

                await context.SaveChangesAsync();
            }

            // Step 1: Open My Favorites to retrieve its anti-forgery token.
            using HttpResponseMessage pageResponse = await client.GetAsync("/Favorites/MyFavorites");

            Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);

            string html = await pageResponse.Content.ReadAsStringAsync();

            Match tokenMatch = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

            Assert.True(tokenMatch.Success, "The Remove from Favorites form should contain an anti-forgery token.");

            string antiforgeryToken = WebUtility.HtmlDecode(tokenMatch.Groups[1].Value);

            // Step 2: Submit Remove from Favorites.
            using FormUrlEncodedContent formContent = new(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = antiforgeryToken,
                    ["petId"] = petId.ToString()
                });

            using HttpResponseMessage response = await client.PostAsync("/Favorites/Remove", formContent);

            // Assert: Redirect to My Favorites.
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            Assert.NotNull(response.Headers.Location);

            Assert.Contains("/Favorites/MyFavorites", response.Headers.Location.ToString(), StringComparison.OrdinalIgnoreCase);

            // Step 3: Verify the favorite was deleted.
            using IServiceScope verificationScope = authenticatedFactory.Services.CreateScope();

            ApplicationDbContext verificationContext = verificationScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            bool favoriteExists = await verificationContext.PetFavorites
                .AsNoTracking()
                .AnyAsync(f => f.UserId == "integration-test-user" && f.PetId == petId);

            Assert.False(favoriteExists);

            // The pet itself must remain in the database.
            Assert.True(await verificationContext.Pets.AsNoTracking().AnyAsync(p => p.Id == petId));
        }

        [Theory]
        [InlineData("/Favorites/Add")]
        [InlineData("/Favorites/Remove")]
        public async Task FavoritesPost_WithoutAntiForgeryToken_ShouldReturnBadRequest(string url)
        {
            // Arrange
            using AuthenticatedWebApplicationFactory authenticatedFactory = new AuthenticatedWebApplicationFactory();

            using HttpClient client = authenticatedFactory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act: Submit POST without an anti-forgery token.
            using FormUrlEncodedContent formContent = new(
                new Dictionary<string, string>
                {
                    ["petId"] = "1"
                });

            using HttpResponseMessage response = await client.PostAsync(url, formContent);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Theory]
        [InlineData("/Favorites/Add")]
        [InlineData("/Favorites/Remove")]
        public async Task FavoritesPost_WithInvalidPetId_ShouldReturnNotFound(string url)
        {
            // Arrange
            using AuthenticatedWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            using (IServiceScope scope = factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new()
                {
                    Id = Guid.NewGuid().ToString(),
                    UserName = "owner@test.com",
                    Email = "owner@test.com"
                };

                ApplicationUser user = new()
                {
                    Id = "integration-test-user",
                    UserName = "integration-test-user@example.com",
                    Email = "integration-test-user@example.com"
                };

                context.Users.AddRange(owner, user);

                Pet pet = new()
                {
                    Name = "Buddy",
                    Species = "Dog",
                    Description = "A friendly dog.",
                    Location = "Sofia",
                    Status = PetStatus.Available,
                    OwnerId = owner.Id
                };

                context.Pets.Add(pet);
                await context.SaveChangesAsync();

                // Provide a Remove form when testing the Remove endpoint.
                if (url.EndsWith("/Remove", StringComparison.Ordinal))
                {
                    context.PetFavorites.Add(new PetFavorite
                    {
                        UserId = user.Id,
                        PetId = pet.Id
                    });

                    await context.SaveChangesAsync();
                }
            }

            string formPage = url.EndsWith("/Add", StringComparison.Ordinal)
                ? "/Pets/Index"
                : "/Favorites/MyFavorites";

            // The Add form is on Pet Details, not Browse Pets.
            if (url.EndsWith("/Add", StringComparison.Ordinal))
            {
                using IServiceScope scope = factory.Services.CreateScope();

                ApplicationDbContext context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                int validPetId = await context.Pets
                    .Select(p => p.Id)
                    .SingleAsync();

                formPage = $"/Pets/Details/{validPetId}";
            }

            using HttpResponseMessage pageResponse = await client.GetAsync(formPage);

            Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);

            string html = await pageResponse.Content.ReadAsStringAsync();

            Match tokenMatch = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

            Assert.True(tokenMatch.Success);

            string token = WebUtility.HtmlDecode(tokenMatch.Groups[1].Value);

            // Act: submit an invalid pet ID with a valid token.
            using FormUrlEncodedContent content = new(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = token,
                    ["petId"] = "0"
                });

            using HttpResponseMessage response = await client.PostAsync(url, content);

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task RemovePost_WithAnotherUsersFavorite_ShouldNotDeleteFavorite()
        {
            // Arrange
            using AuthenticatedWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            int petId;
            string otherUserId;

            using (IServiceScope scope = factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new()
                {
                    Id = Guid.NewGuid().ToString(),
                    UserName = "owner@test.com",
                    Email = "owner@test.com"
                };

                // This is the authenticated user from TestAuthHandler.
                ApplicationUser currentUser = new()
                {
                    Id = "integration-test-user",
                    UserName = "current@test.com",
                    Email = "current@test.com"
                };

                ApplicationUser otherUser = new()
                {
                    Id = Guid.NewGuid().ToString(),
                    UserName = "other@test.com",
                    Email = "other@test.com"
                };

                otherUserId = otherUser.Id;

                context.Users.AddRange(owner, currentUser, otherUser);

                Pet pet = new()
                {
                    Name = "Buddy",
                    Species = "Dog",
                    Description = "A friendly dog.",
                    Location = "Sofia",
                    Status = PetStatus.Available,
                    OwnerId = owner.Id
                };

                context.Pets.Add(pet);
                await context.SaveChangesAsync();

                petId = pet.Id;

                // The favorite belongs to another user.
                context.PetFavorites.Add(new PetFavorite
                {
                    UserId = otherUser.Id,
                    PetId = petId
                });

                await context.SaveChangesAsync();
            }

            // Obtain a valid anti-forgery token from Pet Details.
            using HttpResponseMessage pageResponse =
                await client.GetAsync($"/Pets/Details/{petId}");

            Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);

            string html = await pageResponse.Content.ReadAsStringAsync();

            Match tokenMatch = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

            Assert.True(tokenMatch.Success);

            string token = WebUtility.HtmlDecode(tokenMatch.Groups[1].Value);

            // Act: current user attempts to remove the other user's favorite.
            using FormUrlEncodedContent content = new(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = token,
                    ["petId"] = petId.ToString()
                });

            using HttpResponseMessage response = await client.PostAsync("/Favorites/Remove", content);

            // Assert: controller handles the missing favorite gracefully.
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            Assert.Contains("/Favorites/MyFavorites", response.Headers.Location?.ToString(), StringComparison.OrdinalIgnoreCase);

            // Verify that the other user's favorite still exists.
            using IServiceScope verificationScope = factory.Services.CreateScope();

            ApplicationDbContext verificationContext = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            Assert.True(await verificationContext.PetFavorites.AsNoTracking().AnyAsync(f => f.UserId == otherUserId && f.PetId == petId));
        }
    }
}