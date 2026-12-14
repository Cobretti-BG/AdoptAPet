namespace AdoptAPet.Web.Controllers
{
    using AdoptAPet.Services.Common.DTOs;
    using AdoptAPet.Web.ViewModels.Pets;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Services.Common.Contracts;
    using Services.Common.Errors;
    using Services.Common.Results;
    using System.Security.Claims;

    [Authorize]
    public class FavoritesController : Controller
    {
        private readonly IPetFavoriteService petFavoriteService;

        public FavoritesController(IPetFavoriteService petFavoriteService)
        {
            this.petFavoriteService = petFavoriteService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int petId)
        {
            if (petId <= 0)
            {
                return NotFound();
            }

            string? currentUserId = GetCurrentUserId();

            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                return Challenge();
            }

            ServiceResult result = await petFavoriteService.AddFavoriteAsync(petId, currentUserId);

            if (!result.IsSuccess)
            {
                switch (result.ErrorKey)
                {
                    case ServiceErrorKeys.PetNotFound:
                        return NotFound();

                    case ServiceErrorKeys.UserNotAuthenticated:
                        return Challenge();

                    case ServiceErrorKeys.UserNotFound:
                        return Forbid();

                    case ServiceErrorKeys.FavoriteAlreadyExists:
                        TempData["ErrorMessage"] = result.ErrorMessage
                            ?? ServiceErrorMessages.FavoriteAlreadyExists;
                        break;

                    case ServiceErrorKeys.PetNotAvailable:
                        TempData["ErrorMessage"] = result.ErrorMessage
                            ?? ServiceErrorMessages.PetNotAvailable;
                        break;

                    default:
                        TempData["ErrorMessage"] = result.ErrorMessage
                            ?? "The pet could not be added to your favorites.";
                        break;
                }

                return RedirectToAction("Details", "Pets", new { id = petId });
            }

            TempData["SuccessMessage"] = "Pet added to your favorites.";

            return RedirectToAction("Details", "Pets", new { id = petId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int petId)
        {
            if (petId <= 0)
            {
                return NotFound();
            }

            string? currentUserId = GetCurrentUserId();

            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                return Challenge();
            }

            ServiceResult result = await petFavoriteService.RemoveFavoriteAsync(petId, currentUserId);

            if (!result.IsSuccess)
            {
                switch (result.ErrorKey)
                {
                    case ServiceErrorKeys.UserNotAuthenticated:
                        return Challenge();

                    case ServiceErrorKeys.UserNotFound:
                        return Forbid();

                    case ServiceErrorKeys.FavoriteNotFound:
                        TempData["ErrorMessage"] = result.ErrorMessage
                            ?? ServiceErrorMessages.FavoriteNotFound;
                        break;

                    default:
                        TempData["ErrorMessage"] = result.ErrorMessage
                            ?? "The pet could not be removed from your favorites.";
                        break;
                }

                return RedirectToAction(nameof(MyFavorites));
            }

            TempData["SuccessMessage"] = "Pet removed from your favorites.";

            return RedirectToAction(nameof(MyFavorites));
        }

        [HttpGet]
        public async Task<IActionResult> MyFavorites()
        {
            string? currentUserId = GetCurrentUserId();

            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                return Challenge();
            }

            ServiceResult<IReadOnlyCollection<PetDto>> result = await petFavoriteService.GetUserFavoritesAsync(currentUserId);

            if (!result.IsSuccess || result.Data == null)
            {
                if (result.ErrorKey == ServiceErrorKeys.UserNotAuthenticated)
                {
                    return Challenge();
                }

                if (result.ErrorKey == ServiceErrorKeys.UserNotFound)
                {
                    return Forbid();
                }

                Response.StatusCode = StatusCodes.Status500InternalServerError;

                return View("Error");
            }

            List<PetListingViewModel> viewModels = result.Data
                .Select(pet => new PetListingViewModel
                {
                    Id = pet.Id,
                    Name = pet.Name,
                    Species = pet.Species,
                    Breed = pet.Breed,
                    Gender = pet.Gender,
                    Location = pet.Location,
                    ImageUrl = pet.ImageUrl,
                    Status = pet.Status
                })
                .ToList();

            return View(viewModels);
        }

        private string? GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier);
        }
    }
}
