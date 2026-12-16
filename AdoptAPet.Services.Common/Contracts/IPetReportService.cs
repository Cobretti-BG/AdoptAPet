namespace AdoptAPet.Services.Common.Contracts
{
    using DTOs;
    using Results;

    public interface IPetReportService
    {
        Task<ServiceResult<int>> CreateAsync(CreatePetReportDto dto, string reporterId);

        Task<ServiceResult<IReadOnlyCollection<PetReportDto>>> GetPendingAsync();

        Task<ServiceResult> DismissAsync(int reportId);

        Task<ServiceResult> ResolveAsync(int reportId);
    }
}