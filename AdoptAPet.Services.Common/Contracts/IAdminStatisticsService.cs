namespace AdoptAPet.Services.Common
{
    using DTOs;

    public interface IAdminStatisticsService
    {
        Task<AdminStatisticsDto> GetStatisticsAsync();
    }
}