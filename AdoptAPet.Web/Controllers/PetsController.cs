namespace AdoptAPet.Web.Controllers
{
    using System.Security.Claims;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    using Data.Models.Enums;
    
    using Services.Common.DTOs;
    using Services.Common.Errors;
    using Services.Common.Results;
    using Services.Common.Contracts;
    
    using ViewModels.Pets;

    using GCommon;

    public class PetsController : Controller
    {
        private readonly IPetService petService;
        private readonly IPetFavoriteService petFavoriteService;

        public PetsController(IPetService petService, IPetFavoriteService petFavoriteService)
        {
            this.petService = petService;
            this.petFavoriteService = petFavoriteService;
        }

        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] PetSearchQueryDto query)
        {
            query.PageSize = 9;
            ServiceResult<PagedResult<PetDto>> result = await petService.SearchAvailableAsync(query);

            if (!result.IsSuccess || result.Data == null)
            {
                return View("Error");
            }

            List<PetListingViewModel> petListings = result.Data.Items.Select(pet => new PetListingViewModel
                {
                    Id = pet.Id,
                    Name = pet.Name,
                    Species = pet.Species,
                    Breed = pet.Breed,
                    Gender = pet.Gender,
                    DateOfBirth = pet.DateOfBirth,
                    Location = pet.Location,
                    ImageUrl = pet.ImageUrl,
                    Status = pet.Status
                }).ToList();

            PetSearchViewModel model = new PetSearchViewModel
            {
                Filters = query,
                Pets = new PagedResult<PetListingViewModel>
                {
                    Items = petListings,
                    TotalCount = result.Data.TotalCount,
                    PageNumber = result.Data.PageNumber,
                    PageSize = result.Data.PageSize
                }
            };

            model.Filters.PageNumber = result.Data.PageNumber;
            model.Filters.PageSize = result.Data.PageSize;

            return View(model);
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> MyPets()
        {
            string? currentUserId = GetCurrentUserId();

            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                return Challenge();
            }

            ServiceResult<IReadOnlyCollection<PetDto>> result = await petService.GetByOwnerAsync(currentUserId);

            if (!result.IsSuccess || result.Data == null)
            {
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return View("Error");
            }

            IEnumerable<PetListingViewModel> viewModels = result.Data.Select(pet => new PetListingViewModel
            {
                Id = pet.Id,
                Name = pet.Name,
                Species = pet.Species,
                Breed = pet.Breed,
                Gender = pet.Gender,
                DateOfBirth = pet.DateOfBirth,
                Location = pet.Location,
                ImageUrl = pet.ImageUrl,
                Status = pet.Status
            }).ToList();

            return View(viewModels);
        }
        
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            ServiceResult<PetDto> result = await petService.GetByIdAsync(id);

            if (!result.IsSuccess || result.Data == null)
            {
                return NotFound();
            }

            PetDto petDto = result.Data;

            bool isOwner = GetCurrentUserId() == petDto.OwnerId;

            bool isAdministrator = User.IsInRole(
                ApplicationRoles.Administrator);

            if (petDto.Status == PetStatus.Hidden &&
                !isOwner &&
                !isAdministrator)
            {
                return NotFound();
            }

            PetDetailsViewModel viewModel = new PetDetailsViewModel
            {
                Id = petDto.Id,
                IsOwner = isOwner,
                Name = petDto.Name,
                Species = petDto.Species,
                Breed = petDto.Breed,
                Gender = petDto.Gender,
                DateOfBirth = petDto.DateOfBirth,
                Color = petDto.Color,
                Description = petDto.Description,
                Location = petDto.Location,
                ImageUrl = petDto.ImageUrl,
                Status = petDto.Status
            };

            if (User.Identity?.IsAuthenticated == true && !viewModel.IsOwner)
            {
                string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!string.IsNullOrWhiteSpace(userId))
                {
                    ServiceResult<bool> favoriteResult = await petFavoriteService
                        .IsFavoriteAsync(viewModel.Id, userId);

                    if (favoriteResult.IsSuccess)
                    {
                        viewModel.IsFavorite = favoriteResult.Data;
                    }
                }
            }

            return View(viewModel);
        }

        [Authorize]
        [HttpGet]
        public IActionResult Create()
        {
            return View(new PetFormViewModel());
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PetFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            CreatePetDto dto = new CreatePetDto
            {
                Name = model.Name,
                Species = model.Species,
                Breed = model.Breed,
                Gender = model.Gender,
                DateOfBirth = model.DateOfBirth,
                Color = model.Color,
                Description = model.Description,
                Location = model.Location,
                ImageUrl = model.ImageUrl
            };

            string? userId = GetCurrentUserId();

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            ServiceResult<int> result = await petService.CreateAsync(dto, userId);

            if (!result.IsSuccess)
            {
                ModelState.AddModelError(
                    string.Empty,
                    result.ErrorMessage ?? "The pet could not be created.");

                return View(model);
            }

            TempData["SuccessMessage"] = "Pet listing created successfully.";

            return RedirectToAction(nameof(Details), new { id = result.Data });
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            ServiceResult<PetDto> result = await petService.GetByIdAsync(id);

            if (!result.IsSuccess || result.Data == null)
            {
                return NotFound();
            }

            PetDto pet = result.Data;

            string? userId = GetCurrentUserId();

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            if (pet.OwnerId != userId)
            {
                return Forbid();
            }

            if (pet.Status != PetStatus.Available)
            {
                TempData["ErrorMessage"] =
                    "Only available pet listings can be edited.";

                return RedirectToAction(nameof(Details), new { id });
            }

            PetFormViewModel model = new PetFormViewModel
            {
                Id = pet.Id,
                Name = pet.Name,
                Species = pet.Species,
                Breed = pet.Breed,
                Gender = pet.Gender,
                DateOfBirth = pet.DateOfBirth,
                Color = pet.Color,
                Description = pet.Description,
                Location = pet.Location,
                ImageUrl = pet.ImageUrl
            };

            return View(model);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PetFormViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string? userId = GetCurrentUserId();

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            UpdatePetDto dto = new UpdatePetDto
            {
                Name = model.Name,
                Species = model.Species,
                Breed = model.Breed,
                Gender = model.Gender,
                DateOfBirth = model.DateOfBirth,
                Color = model.Color,
                Description = model.Description,
                Location = model.Location,
                ImageUrl = model.ImageUrl
            };

            ServiceResult result = await petService.UpdateAsync(id, dto, userId);

            if (!result.IsSuccess)
            {
                if (result.ErrorKey == ServiceErrorKeys.PetNotFound)
                {
                    return NotFound();
                }

                if (result.ErrorKey == ServiceErrorKeys.Unauthorized)
                {
                    return Forbid();
                }

                ModelState.AddModelError(
                    string.Empty,
                    result.ErrorMessage ?? "The pet could not be updated.");

                return View(model);
            }

            TempData["SuccessMessage"] = "Pet listing updated successfully.";

            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            ServiceResult<PetDto> result = await petService.GetByIdAsync(id);

            if (!result.IsSuccess || result.Data == null)
            {
                return NotFound();
            }

            PetDto pet = result.Data;

            string? userId = GetCurrentUserId();

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            if (pet.OwnerId != userId)
            {
                return Forbid();
            }

            if (pet.Status == PetStatus.Hidden)
            {
                TempData["ErrorMessage"] =
                    ServiceErrorMessages.HiddenPetCannotBeDeleted;

                return RedirectToAction(nameof(Details), new { id });
            }

            PetDetailsViewModel model = new PetDetailsViewModel
            {
                Id = pet.Id,
                Name = pet.Name,
                Species = pet.Species,
                Breed = pet.Breed,
                Gender = pet.Gender,
                DateOfBirth = pet.DateOfBirth,
                Color = pet.Color,
                Description = pet.Description,
                Location = pet.Location,
                ImageUrl = pet.ImageUrl,
                Status = pet.Status
            };

            return View(model);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (id <= 0)
            {
                return NotFound();
            }
            string? userId = GetCurrentUserId();

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            ServiceResult result = await petService.DeleteAsync(id, userId);

            if (!result.IsSuccess)
            {
                if (result.ErrorKey == ServiceErrorKeys.PetNotFound)
                {
                    return NotFound();
                }

                if (result.ErrorKey == ServiceErrorKeys.Unauthorized)
                {
                    return Forbid();
                }

                TempData["ErrorMessage"] =
                    result.ErrorMessage ?? "The pet could not be deleted.";

                return RedirectToAction(nameof(Details), new { id });
            }

            TempData["SuccessMessage"] = "Pet listing deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        private string? GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier);
        }
    }
}