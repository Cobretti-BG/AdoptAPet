namespace AdoptAPet.Services.Common.Contracts
{
    using Results;

    public interface IPetModerationService
    {
        Task<ServiceResult> HideAsync(int petId);

        Task<ServiceResult> RestoreAsync(int petId);
    }
}