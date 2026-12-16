namespace AdoptAPet.IntegrationTests.Controllers
{
    using AdoptAPet.Data;
    using AdoptAPet.Data.Models;
    using AdoptAPet.Data.Models.Enums;
    using Helpers;
    using Microsoft.AspNetCore.Mvc.Testing;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;
    using System.Net;
    using System.Text.RegularExpressions;
    using Xunit;

    public class AdminPetReportsControllerIntegrationTests
    {
        [Fact]
        public async Task Index_AnonymousUser_ShouldRedirectToLogin()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();

            using HttpClient client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false
                });

            // Act
            HttpResponseMessage response = await client.GetAsync("/Admin/PetReports");

            // Assert
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            Assert.Contains("/Identity/Account/Login", response.Headers.Location?.ToString());
        }

        [Fact]
        public async Task Index_RegularUser_ShouldReturnForbidden()
        {
            // Arrange
            using var factory = new AuthenticatedWebApplicationFactory();

            using HttpClient client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false
                });

            // Act
            HttpResponseMessage response = await client.GetAsync("/Admin/PetReports");

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task Index_Administrator_ShouldDisplayPendingReports()
        {
            // Arrange
            using var factory = new AdminWebApplicationFactory();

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
                    Id = Guid.NewGuid().ToString(),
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
                    Description = "This listing needs administrator review.",
                    Status = PetReportStatus.Pending
                });

                await context.SaveChangesAsync();

                petId = pet.Id;
            }

            using HttpClient client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false
                });

            // Act
            HttpResponseMessage response = await client.GetAsync("/Admin/PetReports");

            string html = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            Assert.Contains("Pending Pet Reports", html);
            Assert.Contains("Buddy", html);
            Assert.Contains("Suspicious listing", html);
            Assert.Contains("This listing needs administrator review.", html);

            Assert.Contains("Dismiss", html);
            Assert.Contains("Resolve &amp; Hide", html);
        }

        [Fact]
        public async Task DismissPost_Administrator_ShouldDismissReportWithoutHidingPet()
        {
            // Arrange
            using var factory = new AdminWebApplicationFactory();

            int petId;
            int reportId;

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
                    Id = Guid.NewGuid().ToString(),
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

                PetReport report = new PetReport
                {
                    PetId = pet.Id,
                    ReporterId = reporter.Id,
                    Reason = PetReportReason.SuspiciousListing,
                    Status = PetReportStatus.Pending
                };

                context.PetReports.Add(report);
                await context.SaveChangesAsync();

                petId = pet.Id;
                reportId = report.Id;
            }

            using HttpClient client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    HandleCookies = true
                });

            // Retrieve a valid anti-forgery token from the Admin page.
            HttpResponseMessage getResponse = await client.GetAsync("/Admin/PetReports");

            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

            string html = await getResponse.Content.ReadAsStringAsync();

            Match tokenMatch = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

            Assert.True(tokenMatch.Success, "Anti-forgery token was not found on the Admin Reports page.");

            string token = tokenMatch.Groups[1].Value;

            using FormUrlEncodedContent content = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = token
                });

            // Act
            HttpResponseMessage response = await client.PostAsync($"/Admin/PetReports/Dismiss?reportId={reportId}", content);

            // Assert
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            using IServiceScope verificationScope = factory.Services.CreateScope();

            ApplicationDbContext verificationContext = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            PetReport savedReport = await verificationContext.PetReports
                .AsNoTracking()
                .SingleAsync(r => r.Id == reportId);

            Pet savedPet = await verificationContext.Pets
                .AsNoTracking()
                .SingleAsync(p => p.Id == petId);

            Assert.Equal(PetReportStatus.Dismissed, savedReport.Status);
            Assert.NotNull(savedReport.ReviewedOn);

            Assert.Equal(PetStatus.Available, savedPet.Status);
        }

        [Fact]
        public async Task ResolvePost_Administrator_ShouldResolveReportAndHidePet()
        {
            // Arrange
            using var factory = new AdminWebApplicationFactory();

            int petId;
            int reportId;
            int adoptionRequestId;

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
                    Id = Guid.NewGuid().ToString(),
                    UserName = "reporter@test.com",
                    Email = "reporter@test.com"
                };

                ApplicationUser applicant = new ApplicationUser
                {
                    Id = Guid.NewGuid().ToString(),
                    UserName = "applicant@test.com",
                    Email = "applicant@test.com"
                };

                context.Users.AddRange(owner, reporter, applicant);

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

                PetReport report = new PetReport
                {
                    PetId = pet.Id,
                    ReporterId = reporter.Id,
                    Reason = PetReportReason.SuspiciousListing,
                    Description = "This listing appears suspicious.",
                    Status = PetReportStatus.Pending
                };

                AdoptionRequest adoptionRequest = new AdoptionRequest
                {
                    PetId = pet.Id,
                    ApplicantId = applicant.Id,
                    Message = "I would like to adopt Buddy.",
                    Status = AdoptionRequestStatus.Pending
                };

                context.PetReports.Add(report);
                context.AdoptionRequests.Add(adoptionRequest);
                await context.SaveChangesAsync();

                petId = pet.Id;
                reportId = report.Id;
                adoptionRequestId = adoptionRequest.Id;
            }

            using HttpClient client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    HandleCookies = true
                });

            // Retrieve a valid anti-forgery token.
            HttpResponseMessage getResponse = await client.GetAsync("/Admin/PetReports");

            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

            string html = await getResponse.Content.ReadAsStringAsync();

            Match tokenMatch = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

            Assert.True(tokenMatch.Success, "Anti-forgery token was not found on the Admin Reports page.");

            string token = tokenMatch.Groups[1].Value;

            using FormUrlEncodedContent content = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = token
                });

            // Act
            HttpResponseMessage response = await client.PostAsync($"/Admin/PetReports/Resolve?reportId={reportId}", content);

            // Assert
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            using IServiceScope verificationScope = factory.Services.CreateScope();

            ApplicationDbContext verificationContext = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            PetReport savedReport = await verificationContext.PetReports
                .AsNoTracking()
                .SingleAsync(r => r.Id == reportId);

            Pet savedPet = await verificationContext.Pets
                .AsNoTracking()
                .SingleAsync(p => p.Id == petId);

            AdoptionRequest savedRequest = await verificationContext.AdoptionRequests
                    .AsNoTracking()
                    .SingleAsync(r => r.Id == adoptionRequestId);

            Assert.Equal(PetReportStatus.Resolved, savedReport.Status);
            Assert.NotNull(savedReport.ReviewedOn);

            Assert.Equal(PetStatus.Hidden, savedPet.Status);

            Assert.Equal(AdoptionRequestStatus.Rejected, savedRequest.Status);
        }

        [Theory]
        [InlineData("Dismiss")]
        [InlineData("Resolve")]
        public async Task ModerationPost_WithoutAntiforgeryToken_ShouldReturnBadRequest(string action)
        {
            // Arrange
            using var factory = new AdminWebApplicationFactory();

            int petId;
            int reportId;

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
                    Id = Guid.NewGuid().ToString(),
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

                PetReport report = new PetReport
                {
                    PetId = pet.Id,
                    ReporterId = reporter.Id,
                    Reason = PetReportReason.SuspiciousListing,
                    Status = PetReportStatus.Pending
                };

                context.PetReports.Add(report);
                await context.SaveChangesAsync();

                petId = pet.Id;
                reportId = report.Id;
            }

            using HttpClient client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false
                });

            // Deliberately omit the anti-forgery token.
            using FormUrlEncodedContent content =new FormUrlEncodedContent(new Dictionary<string, string>());

            // Act
            HttpResponseMessage response = await client.PostAsync($"/Admin/PetReports/{action}?reportId={reportId}", content);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            using IServiceScope verificationScope = factory.Services.CreateScope();

            ApplicationDbContext verificationContext = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            PetReport savedReport = await verificationContext.PetReports
                .AsNoTracking()
                .SingleAsync(r => r.Id == reportId);

            Pet savedPet = await verificationContext.Pets
                .AsNoTracking()
                .SingleAsync(p => p.Id == petId);

            // Neither administrative operation should have executed.
            Assert.Equal(PetReportStatus.Pending, savedReport.Status);
            Assert.Null(savedReport.ReviewedOn);
            Assert.Equal(PetStatus.Available, savedPet.Status);
        }

        [Theory]
        [InlineData("Dismiss")]
        [InlineData("Resolve")]
        public async Task ModerationPost_RegularUser_ShouldReturnForbidden(string action)
        {
            // Arrange
            using var factory = new AuthenticatedWebApplicationFactory();

            int petId;
            int reportId;
            int tokenPetId;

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

                Pet reportedPet = new Pet
                {
                    Name = "Buddy",
                    Species = "Dog",
                    Description = "A friendly dog.",
                    Location = "Sofia",
                    Status = PetStatus.Available,
                    OwnerId = owner.Id
                };

                Pet tokenPet = new Pet
                {
                    Name = "Luna",
                    Species = "Cat",
                    Description = "A friendly cat.",
                    Location = "Sofia",
                    Status = PetStatus.Available,
                    OwnerId = owner.Id
                };

                context.Pets.AddRange(reportedPet, tokenPet);
                await context.SaveChangesAsync();

                PetReport report = new PetReport
                {
                    PetId = reportedPet.Id,
                    ReporterId = reporter.Id,
                    Reason = PetReportReason.SuspiciousListing,
                    Status = PetReportStatus.Pending
                };

                context.PetReports.Add(report);
                await context.SaveChangesAsync();

                petId = reportedPet.Id;
                tokenPetId = tokenPet.Id;
                reportId = report.Id;
            }

            using HttpClient client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    HandleCookies = true
                });

            /* Retrieve a valid anti-forgery token from a public form accessible to this regular user. */
            HttpResponseMessage getResponse = await client.GetAsync($"/PetReports/Create?petId={tokenPetId}");

            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

            string html = await getResponse.Content.ReadAsStringAsync();

            Match tokenMatch = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

            Assert.True(tokenMatch.Success, "Anti-forgery token was not found.");

            string token = tokenMatch.Groups[1].Value;

            using FormUrlEncodedContent content = new FormUrlEncodedContent(
                    new Dictionary<string, string>
                    {
                        ["__RequestVerificationToken"] = token
                    });

            // Act
            HttpResponseMessage response = await client.PostAsync($"/Admin/PetReports/{action}?reportId={reportId}", content);

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

            using IServiceScope verificationScope = factory.Services.CreateScope();

            ApplicationDbContext verificationContext = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            PetReport savedReport = await verificationContext.PetReports
                .AsNoTracking()
                .SingleAsync(r => r.Id == reportId);

            Pet savedPet = await verificationContext.Pets
                .AsNoTracking()
                .SingleAsync(p => p.Id == petId);

            Assert.Equal(PetReportStatus.Pending, savedReport.Status);
            Assert.Null(savedReport.ReviewedOn);
            Assert.Equal(PetStatus.Available, savedPet.Status);
        }

    }
}