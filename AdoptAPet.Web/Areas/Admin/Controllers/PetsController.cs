namespace AdoptAPet.Web.Areas.Admin.Controllers
{
    using AdoptAPet.Services.Common.Errors;
    
    using GCommon;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Services.Common.Contracts;
    using Services.Common.DTOs;
    using Services.Common.Results;
    
    using Web.ViewModels.Admin;

    [Area("Admin")]
    [Authorize(Roles = ApplicationRoles.Administrator)]
    public class PetsController : Controller
    {
        private readonly IPetService petService;
        private readonly IPetModerationService petModerationService;

        public PetsController(IPetService petService, IPetModerationService petModerationService)
        {
            this.petService = petService;
            this.petModerationService = petModerationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] PetSearchQueryDto query)
        {
            ServiceResult<PagedResult<PetDto>> result = await petService.SearchAsync(query);

            if (!result.IsSuccess || result.Data == null)
            {
                return View("Error");
            }

            AdminPetsIndexViewModel model = new AdminPetsIndexViewModel
            {
                Filters = query,
                Pets = result.Data
            };

            // Preserve normalized pagination settings.
            model.Filters.PageNumber = result.Data.PageNumber;
            model.Filters.PageSize = result.Data.PageSize;

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            ServiceResult<PetDto> result = await petService.GetByIdAsync(id);

            if (!result.IsSuccess || result.Data == null)
            {
                return NotFound();
            }

            return View(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Hide(int id)
        {
            ServiceResult result = await petModerationService.HideAsync(id);

            if (!result.IsSuccess)
            {
                if (result.ErrorKey == ServiceErrorKeys.PetNotFound)
                {
                    return NotFound();
                }

                TempData["ErrorMessage"] = result.ErrorMessage
                    ?? "The pet listing could not be hidden.";

                return RedirectToAction(nameof(Details), new { id });
            }

            TempData["SuccessMessage"] = "The pet listing has been hidden successfully.";

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id)
        {
            ServiceResult result = await petModerationService.RestoreAsync(id);

            if (!result.IsSuccess)
            {
                if (result.ErrorKey == ServiceErrorKeys.PetNotFound)
                {
                    return NotFound();
                }

                TempData["ErrorMessage"] = result.ErrorMessage ?? "The pet listing could not be restored.";

                return RedirectToAction(nameof(Details), new { id });
            }

            TempData["SuccessMessage"] = "The pet listing has been restored successfully.";

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}