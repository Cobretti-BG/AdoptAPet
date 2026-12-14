namespace AdoptAPet.Services.Common.Contracts
{
    using DTOs;
    using Results;

    public interface IPetFavoriteService
    {
        Task<ServiceResult> AddFavoriteAsync(int petId, string userId);

        Task<ServiceResult> RemoveFavoriteAsync(int petId, string userId);

        Task<ServiceResult<IReadOnlyCollection<PetDto>>> GetUserFavoritesAsync(string userId);
    }
}
