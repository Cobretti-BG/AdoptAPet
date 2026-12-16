namespace AdoptAPet.Web.Controllers
{
    using AdoptAPet.Data.Models.Enums;
    using AdoptAPet.Services.Common.DTOs;
    using AdoptAPet.Services.Common.Errors;
    using AdoptAPet.Services.Common.Results;
    using AdoptAPet.Web.ViewModels.PetReports;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    using Services.Common.Contracts;
    using System.Security.Claims;

    [Authorize]
    public class PetReportsController : Controller
    {
        private readonly IPetReportService petReportService;
        private readonly IPetService petService;

        public PetReportsController(IPetReportService petReportService, IPetService petService)
        {
            this.petReportService = petReportService;
            this.petService = petService;
        }


        [HttpGet]
        public async Task<IActionResult> Create(int petId)
        {
            if (petId <= 0)
            {
                return NotFound();
            }

            string? reporterId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(reporterId))
            {
                return Challenge();
            }

            ServiceResult<PetDto> result = await petService.GetByIdAsync(petId);

            if (!result.IsSuccess || result.Data == null)
            {
                return NotFound();
            }

            PetDto pet = result.Data;

            if (pet.Status != PetStatus.Available)
            {
                return NotFound();
            }

            if (pet.OwnerId == reporterId)
            {
                return Forbid();
            }

            PetReportFormViewModel model = new PetReportFormViewModel
            {
                PetId = pet.Id,
                PetName = pet.Name ?? pet.Species ?? string.Empty
            };

            return View(model);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PetReportFormViewModel model)
        {
            if (model.PetId <= 0)
            {
                return NotFound();
            }

            string? reporterId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(reporterId))
            {
                return Challenge();
            }

            ServiceResult<PetDto> petResult = await petService.GetByIdAsync(model.PetId);

            if (!petResult.IsSuccess || petResult.Data == null)
            {
                return NotFound();
            }

            model.PetName = petResult.Data.Name ?? petResult.Data.Species;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            CreatePetReportDto dto = new CreatePetReportDto
            {
                PetId = model.PetId,
                Reason = model.Reason!.Value,
                Description = model.Description
            };

            ServiceResult<int> result = await petReportService.CreateAsync(dto, reporterId);

            if (!result.IsSuccess)
            {
                if (result.ErrorKey == ServiceErrorKeys.PetNotFound)
                {
                    return NotFound();
                }

                if (result.ErrorKey == ServiceErrorKeys.UserNotAuthenticated)
                {
                    return Challenge();
                }

                ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Unable to submit the report.");

                return View(model);
            }

            TempData["SuccessMessage"] = "Your report has been submitted successfully. Thank you for helping keep our community safe!";

            return RedirectToAction("Details", "Pets", new { id = model.PetId });
        }
    }
}