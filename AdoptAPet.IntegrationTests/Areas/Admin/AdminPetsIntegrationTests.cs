namespace AdoptAPet.IntegrationTests.Areas.Admin
{
    using Microsoft.AspNetCore.Mvc.Testing;
    using Microsoft.Extensions.DependencyInjection;
    using System.Net;
    using System.Text.RegularExpressions;

    using Data;
    using Data.Models;
    using Data.Models.Enums;
    
    using Helpers;

    public class AdminPetsIntegrationTests
    {
        [Fact]
        public async Task Index_WhenAnonymous_ShouldRedirectToLogin()
        {
            // Arrange
            using CustomWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            using HttpResponseMessage response = await client.GetAsync("/Admin/Pets");

            // Assert
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.NotNull(response.Headers.Location);

            Assert.Contains("/Identity/Account/Login", response.Headers.Location.ToString());
        }

        [Fact]
        public async Task Index_WhenRegularUser_ShouldBeForbidden()
        {
            // Arrange
            using AuthenticatedWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            using HttpResponseMessage response = await client.GetAsync("/Admin/Pets");

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task Index_WhenAdministrator_ShouldReturnSuccess()
        {
            // Arrange
            using AdminWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            using HttpResponseMessage response = await client.GetAsync("/Admin/Pets");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task Details_WhenRegularUser_ShouldBeForbidden()
        {
            // Arrange
            using AuthenticatedWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            using HttpResponseMessage response = await client.GetAsync("/Admin/Pets/Details/1");

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task Details_WhenPetDoesNotExist_ShouldReturn404()
        {
            // Arrange
            using AdminWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            using HttpResponseMessage response = await client.GetAsync("/Admin/Pets/Details/999999");

            string html = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            Assert.Contains("Oops! This page wandered off.", html);
        }

        [Fact]
        public async Task Hide_WhenAdminHidesAvailablePet_ShouldRedirectAndUpdateStatus()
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
                    Id = "admin-hide-owner",
                    UserName = "admin-hide-owner@test.com",
                    Email = "admin-hide-owner@test.com"
                };

                context.Users.Add(owner);

                Pet pet = new()
                {
                    Name = "LunaHideTest",
                    Species = "Cat",
                    Description = "A friendly cat.",
                    Location = "Varna",
                    Gender = PetGender.Female,
                    Status = PetStatus.Available,
                    OwnerId = owner.Id,
                    CreatedOn = DateTime.UtcNow
                };

                context.Pets.Add(pet);
                await context.SaveChangesAsync();

                petId = pet.Id;
            }


            // Act

            // Retrieve the Admin Details page containing the Hide form.
            using HttpResponseMessage detailsResponse = await client.GetAsync($"/Admin/Pets/Details/{petId}");

            Assert.Equal(HttpStatusCode.OK, detailsResponse.StatusCode);

            string html = await detailsResponse.Content.ReadAsStringAsync();

            // Extract the anti-forgery token from the form.
            Match tokenMatch = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

            Assert.True(tokenMatch.Success, "The Admin Details page should contain an anti-forgery token.");

            string antiforgeryToken = WebUtility.HtmlDecode(tokenMatch.Groups[1].Value);

            // Submit the token as a form field.
            // The same HttpClient retains the anti-forgery cookie.
            using FormUrlEncodedContent formContent = new(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = antiforgeryToken
                });

            using HttpResponseMessage response = await client.PostAsync($"/Admin/Pets/Hide/{petId}", formContent);

            // Assert
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            Assert.Contains($"/Admin/Pets/Details/{petId}", response.Headers.Location?.ToString(), StringComparison.OrdinalIgnoreCase);

            using IServiceScope verificationScope = factory.Services.CreateScope();

            ApplicationDbContext verificationContext = verificationScope
                .ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Pet? savedPet = await verificationContext.Pets.FindAsync(petId);

            Assert.NotNull(savedPet);
            Assert.Equal(PetStatus.Hidden, savedPet.Status);
        }

        [Fact]
        public async Task Hide_WhenUserIsAnonymous_ShouldRedirectToLogin()
        {
            // Arrange
            using CustomWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            using HttpResponseMessage response = await client.PostAsync("/Admin/Pets/Hide/1", content: null);

            // Assert
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            Assert.Contains("/Identity/Account/Login", response.Headers.Location?.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Hide_WhenUserIsRegularUser_ShouldBeForbidden()
        {
            // Arrange
            using AuthenticatedWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            using HttpResponseMessage response = await client.PostAsync("/Admin/Pets/Hide/1", content: null);

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task Restore_WhenAdminRestoresHiddenPet_ShouldRedirectAndUpdateStatus()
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
                    Id = "admin-restore-owner",
                    UserName = "admin-restore-owner@test.com",
                    Email = "admin-restore-owner@test.com"
                };

                context.Users.Add(owner);

                Pet pet = new()
                {
                    Name = "BellaRestoreTest",
                    Species = "Dog",
                    Description = "A friendly dog.",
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
            using HttpResponseMessage detailsResponse = await client.GetAsync($"/Admin/Pets/Details/{petId}");

            Assert.Equal(HttpStatusCode.OK, detailsResponse.StatusCode);

            string html = await detailsResponse.Content.ReadAsStringAsync();

            Match tokenMatch = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

            Assert.True(tokenMatch.Success, "The Admin Details page should contain an anti-forgery token.");

            string antiforgeryToken = WebUtility.HtmlDecode(tokenMatch.Groups[1].Value);

            using FormUrlEncodedContent formContent = new(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = antiforgeryToken
                });

            using HttpResponseMessage response = await client.PostAsync($"/Admin/Pets/Restore/{petId}", formContent);

            // Assert
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            Assert.Contains($"/Admin/Pets/Details/{petId}", response.Headers.Location?.ToString(), StringComparison.OrdinalIgnoreCase);

            using IServiceScope verificationScope = factory.Services.CreateScope();

            ApplicationDbContext verificationContext = verificationScope
                .ServiceProvider.GetRequiredService<ApplicationDbContext>();

            Pet? savedPet = await verificationContext.Pets.FindAsync(petId);

            Assert.NotNull(savedPet);
            Assert.Equal(PetStatus.Available, savedPet.Status);
        }

        [Fact]
        public async Task Restore_WhenUserIsAnonymous_ShouldRedirectToLogin()
        {
            // Arrange
            using CustomWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            using HttpResponseMessage response = await client.PostAsync("/Admin/Pets/Restore/1", content: null);

            // Assert
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            Assert.Contains("/Identity/Account/Login", response.Headers.Location?.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Restore_WhenUserIsRegularUser_ShouldBeForbidden()
        {
            // Arrange
            using AuthenticatedWebApplicationFactory factory = new();

            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    BaseAddress = new Uri("https://localhost")
                });

            // Act
            using HttpResponseMessage response = await client.PostAsync("/Admin/Pets/Restore/1", content: null);

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

    }
}