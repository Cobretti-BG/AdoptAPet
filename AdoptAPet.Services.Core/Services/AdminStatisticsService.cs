namespace AdoptAPet.Services.Core
{
    using Microsoft.EntityFrameworkCore;

    using AdoptAPet.Data;
    using AdoptAPet.Data.Models.Enums;
    using AdoptAPet.Services.Common;
    using AdoptAPet.Services.Common.DTOs;

    public class AdminStatisticsService : IAdminStatisticsService
    {
        private readonly ApplicationDbContext context;

        public AdminStatisticsService(ApplicationDbContext context)
        {
            this.context = context;
        }

        public async Task<AdminStatisticsDto> GetStatisticsAsync()
        {
            AdminStatisticsDto statistics = new AdminStatisticsDto
            {
                TotalPets = await context.Pets
                    .CountAsync(),

                AdoptedPets = await context.Pets
                    .CountAsync(p => p.Status == PetStatus.Adopted),

                AvailablePets = await context.Pets
                    .CountAsync(p => p.Status == PetStatus.Available),

                PendingRequests = await context.AdoptionRequests
                    .CountAsync(r => r.Status == AdoptionRequestStatus.Pending),

                HiddenPets = await context.Pets
                    .CountAsync(p => p.Status == PetStatus.Hidden)
            };

            return statistics;
        }
    }
}
