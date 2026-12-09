namespace AdoptAPet.Services.Core.Tests.Helpers
{
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Diagnostics;

    using Data.Models.Enums;

    public sealed class CompetingAdoptionRequestInterceptor : SaveChangesInterceptor
    {
        private readonly int petId;
        private readonly string applicantId;
        private bool hasInsertedCompetingRequest;

        public CompetingAdoptionRequestInterceptor(int petId, string applicantId)
        {
            this.petId = petId;
            this.applicantId = applicantId;
        }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (hasInsertedCompetingRequest)
            {
                return result;
            }

            hasInsertedCompetingRequest = true;

            DbContext context = eventData.Context
                ?? throw new InvalidOperationException(
                    "The DbContext is required for this test.");

            // Direct SQL avoids recursively calling SaveChangesAsync().
            await context.Database.ExecuteSqlInterpolatedAsync($@"
                INSERT INTO AdoptionRequests
                    (PetId, ApplicantId, Message, Status, CreatedOn)
                VALUES
                    (
                        {petId},
                        {applicantId},
                        {"Competing adoption request."},
                        {(int)AdoptionRequestStatus.Pending},
                        {DateTime.UtcNow}
                    );
                ", cancellationToken);

            return result;
        }
    }
}