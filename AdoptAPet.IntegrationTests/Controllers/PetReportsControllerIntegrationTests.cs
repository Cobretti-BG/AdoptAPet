namespace AdoptAPet.IntegrationTests.Controllers
{
    using AdoptAPet.Services.Common.Errors;
    using Data;
    using Data.Models;
    using Data.Models.Enums;
    using Helpers;
    using Microsoft.AspNetCore.Mvc.Testing;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;
    using System.Net;
    using System.Net.Http;
    using System.Text.RegularExpressions;
    using Xunit;

    public class PetReportsControllerIntegrationTests
    {
        [Fact]
        public async Task CreateGet_AnonymousUser_ShouldRedirectToLogin()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();

            using HttpClient client = factory.CreateClient(
                new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false
                });

            // Act
            HttpResponseMessage response = await client.GetAsync("/PetReports/Create?petId=1");

            // Assert
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            Assert.Contains("/Identity/Account/Login", response.Headers.Location?.ToString());
        }

        [Fact]
        public async Task CreateGet_WithAvailablePet_ShouldDisplayForm()
        {
            // Arrange
            using var factory = new AuthenticatedWebApplicationFactory();

            int petId;

            using (IServiceScope scope = factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new ApplicationUser
                {
                    Id = Guid.NewGuid().ToString(),
                    UserName = "owner@test.com",
                    Email = "owner@test.com"
                };

                context.Users.Add(owner);

                Pet pet = new Pet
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
            }

            using HttpClient client = factory.CreateClient();

            // Act
            HttpResponseMessage response = await client.GetAsync($"/PetReports/Create?petId={petId}");

            string html = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("Report Pet Listing", html);
            Assert.Contains("Buddy", html);
            Assert.Contains("Submit Report", html);
        }

        [Fact]
        public async Task CreateGet_WithOwnPet_ShouldReturnForbidden()
        {
            // Arrange
            using var factory = new AuthenticatedWebApplicationFactory();

            int petId;

            using (IServiceScope scope = factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new ApplicationUser
                {
                    Id = "integration-test-user",
                    UserName = "owner@test.com",
                    Email = "owner@test.com"
                };

                context.Users.Add(owner);

                Pet pet = new Pet
                {
                    Name = "My Pet",
                    Species = "Cat",
                    Description = "A lovely cat.",
                    Location = "Sofia",
                    Status = PetStatus.Available,
                    OwnerId = owner.Id
                };

                context.Pets.Add(pet);
                await context.SaveChangesAsync();

                petId = pet.Id;
            }

            using HttpClient client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false
                });

            // Act
            HttpResponseMessage response = await client.GetAsync($"/PetReports/Create?petId={petId}");

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Theory]
        [InlineData(PetStatus.Adopted)]
        [InlineData(PetStatus.Hidden)]
        public async Task CreateGet_WithUnavailablePet_ShouldReturnNotFound(PetStatus status)
        {
            // Arrange
            using var factory = new AuthenticatedWebApplicationFactory();

            int petId;

            using (IServiceScope scope = factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new ApplicationUser
                {
                    Id = Guid.NewGuid().ToString(),
                    UserName = "owner@test.com",
                    Email = "owner@test.com"
                };

                context.Users.Add(owner);

                Pet pet = new Pet
                {
                    Name = "Buddy",
                    Species = "Dog",
                    Description = "A friendly dog.",
                    Location = "Sofia",
                    Status = status,
                    OwnerId = owner.Id
                };

                context.Pets.Add(pet);
                await context.SaveChangesAsync();

                petId = pet.Id;
            }

            using HttpClient client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false
                });

            // Act
            HttpResponseMessage response =
                await client.GetAsync($"/PetReports/Create?petId={petId}");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(999999)]
        public async Task CreateGet_WithInvalidOrMissingPet_ShouldReturnNotFound(int petId)
        {
            // Arrange
            using var factory = new AuthenticatedWebApplicationFactory();

            using HttpClient client = factory.CreateClient(
                new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false
                });

            // Act
            HttpResponseMessage response = await client.GetAsync($"/PetReports/Create?petId={petId}");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task CreatePost_WithValidReport_ShouldSaveAndRedirectToPetDetails()
        {
            // Arrange
            using var factory = new AuthenticatedWebApplicationFactory();

            int petId;

            using (IServiceScope scope = factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new ApplicationUser
                {
                    Id = Guid.NewGuid().ToString(),
                    UserName = "owner@test.com",
                    Email = "owner@test.com"
                };

                ApplicationUser reporter = new ApplicationUser
                {
                    Id = "integration-test-user",
                    UserName = "reporter@test.com",
                    Email = "reporter@test.com"
                };

                context.Users.AddRange(owner, reporter);

                Pet pet = new Pet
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
            }

            using HttpClient client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    HandleCookies = true
                });

            // Retrieve a valid anti-forgery token.
            HttpResponseMessage getResponse = await client.GetAsync($"/PetReports/Create?petId={petId}");

            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

            string html = await getResponse.Content.ReadAsStringAsync();

            Match tokenMatch = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

            Assert.True(tokenMatch.Success, "Anti-forgery token was not found in the report form.");

            string token = tokenMatch.Groups[1].Value;

            using FormUrlEncodedContent content = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["PetId"] = petId.ToString(),
                    ["Reason"] = ((int)PetReportReason.SuspiciousListing).ToString(),
                    ["Description"] = "This listing appears suspicious.",
                    ["__RequestVerificationToken"] = token
                });

            // Act
            HttpResponseMessage response = await client.PostAsync("/PetReports/Create", content);

            // Assert
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            Assert.Contains($"/Pets/Details/{petId}", response.Headers.Location?.ToString());

            using IServiceScope verificationScope = factory.Services.CreateScope();

            ApplicationDbContext verificationContext = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            PetReport savedReport = await verificationContext.PetReports
                .AsNoTracking()
                .SingleAsync(r =>
                    r.PetId == petId &&
                    r.ReporterId == "integration-test-user");

            Assert.Equal(PetReportReason.SuspiciousListing, savedReport.Reason);

            Assert.Equal("This listing appears suspicious.", savedReport.Description);

            Assert.Equal(PetReportStatus.Pending, savedReport.Status);
            Assert.Null(savedReport.ReviewedOn);
        }

        [Fact]
        public async Task CreatePost_WithoutAntiforgeryToken_ShouldReturnBadRequest()
        {
            // Arrange
            using var factory = new AuthenticatedWebApplicationFactory();

            int petId;

            using (IServiceScope scope = factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new ApplicationUser
                {
                    Id = Guid.NewGuid().ToString(),
                    UserName = "owner@test.com",
                    Email = "owner@test.com"
                };

                context.Users.Add(owner);

                Pet pet = new Pet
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
            }

            using HttpClient client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false
                });

            // Deliberately omit the anti-forgery token.
            using FormUrlEncodedContent content = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["PetId"] = petId.ToString(),
                    ["Reason"] = ((int)PetReportReason.SuspiciousListing).ToString(),
                    ["Description"] = "Suspicious listing."
                });

            // Act
            HttpResponseMessage response = await client.PostAsync("/PetReports/Create", content);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            using IServiceScope verificationScope = factory.Services.CreateScope();

            ApplicationDbContext verificationContext = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            Assert.False(await verificationContext.PetReports.AnyAsync(r => r.PetId == petId));
        }

        [Fact]
        public async Task CreatePost_WithDuplicatePendingReport_ShouldDisplayError()
        {
            // Arrange
            using var factory = new AuthenticatedWebApplicationFactory();

            int petId;

            using (IServiceScope scope = factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new ApplicationUser
                {
                    Id = Guid.NewGuid().ToString(),
                    UserName = "owner@test.com",
                    Email = "owner@test.com"
                };

                ApplicationUser reporter = new ApplicationUser
                {
                    Id = "integration-test-user",
                    UserName = "reporter@test.com",
                    Email = "reporter@test.com"
                };

                context.Users.AddRange(owner, reporter);

                Pet pet = new Pet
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

                context.PetReports.Add(new PetReport
                {
                    PetId = pet.Id,
                    ReporterId = reporter.Id,
                    Reason = PetReportReason.SuspiciousListing,
                    Status = PetReportStatus.Pending
                });

                await context.SaveChangesAsync();

                petId = pet.Id;
            }

            using HttpClient client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    HandleCookies = true
                });

            // Retrieve the anti-forgery token.
            HttpResponseMessage getResponse = await client.GetAsync($"/PetReports/Create?petId={petId}");

            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

            string html = await getResponse.Content.ReadAsStringAsync();

            Match tokenMatch = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

            Assert.True(tokenMatch.Success);

            string token = tokenMatch.Groups[1].Value;

            using FormUrlEncodedContent content = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["PetId"] = petId.ToString(),
                    ["Reason"] = ((int)PetReportReason.MisleadingInformation).ToString(),
                    ["Description"] = "Submitting the same listing again.",
                    ["__RequestVerificationToken"] = token
                });

            // Act
            HttpResponseMessage response = await client.PostAsync("/PetReports/Create", content);

            string responseHtml = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            Assert.Contains(ServiceErrorMessages.ReportAlreadyPending, responseHtml);

            using IServiceScope verificationScope = factory.Services.CreateScope();

            ApplicationDbContext verificationContext = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            Assert.Equal(1, await verificationContext.PetReports.CountAsync(r => r.PetId == petId && r.ReporterId == "integration-test-user"));
        }

        [Fact]
        public async Task CreatePost_WithOwnPet_ShouldRejectReport()
        {
            // Arrange
            using var factory = new AuthenticatedWebApplicationFactory();

            int petId;
            int otherPetId;

            using (IServiceScope scope = factory.Services.CreateScope())
            {
                ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                ApplicationUser owner = new ApplicationUser
                {
                    Id = "integration-test-user",
                    UserName = "owner@test.com",
                    Email = "owner@test.com"
                };

                context.Users.Add(owner);

                Pet pet = new Pet
                {
                    Name = "My Pet",
                    Species = "Cat",
                    Description = "A lovely cat.",
                    Location = "Sofia",
                    Status = PetStatus.Available,
                    OwnerId = owner.Id
                };


                context.Pets.Add(pet);

                /* Create another owner and pet so the authenticated test user can access a valid reporting form. */
                ApplicationUser otherOwner = new ApplicationUser
                {
                    Id = Guid.NewGuid().ToString(),
                    UserName = "other-owner@test.com",
                    Email = "other-owner@test.com"
                };

                context.Users.Add(otherOwner);

                Pet otherPet = new Pet
                {
                    Name = "Buddy",
                    Species = "Dog",
                    Description = "A friendly dog.",
                    Location = "Sofia",
                    Status = PetStatus.Available,
                    OwnerId = otherOwner.Id
                };

                context.Pets.Add(otherPet);

                await context.SaveChangesAsync();

                petId = pet.Id;
                otherPetId = otherPet.Id;

            }

            using HttpClient client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    HandleCookies = true
                });

            /* The owner cannot open the reporting form.
               Obtain a valid anti-forgery token from another accessible application form. */

            HttpResponseMessage getResponse = await client.GetAsync($"/PetReports/Create?petId={otherPetId}");

            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

            string html = await getResponse.Content.ReadAsStringAsync();

            Match tokenMatch = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

            /* If the home page has no form, obtain a token from an existing authenticated form instead. */
            Assert.True(tokenMatch.Success, "Use an existing form page containing an anti-forgery token.");

            string token = tokenMatch.Groups[1].Value;

            using FormUrlEncodedContent content = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["PetId"] = petId.ToString(),
                    ["Reason"] = ((int)PetReportReason.SuspiciousListing).ToString(),
                    ["Description"] = "Attempting to report my own pet.",
                    ["__RequestVerificationToken"] = token
                });

            // Act
            HttpResponseMessage response = await client.PostAsync("/PetReports/Create", content);

            string responseHtml = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            Assert.Contains(ServiceErrorMessages.CannotReportOwnPet, responseHtml);

            using IServiceScope verificationScope = factory.Services.CreateScope();

            ApplicationDbContext verificationContext = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            Assert.False(await verificationContext.PetReports.AnyAsync(r => r.PetId == petId));
        }
    }
}