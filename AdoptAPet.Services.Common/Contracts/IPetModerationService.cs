namespace AdoptAPet.Services.Common.Contracts
{
    using AdoptAPet.Services.Common.Results;

    public interface IPetModerationService
    {
        Task<ServiceResult> HideAsync(int petId);

        Task<ServiceResult> RestoreAsync(int petId);
    }
}