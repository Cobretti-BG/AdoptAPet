namespace AdoptAPet.Web.Areas.Admin.Controllers
{
    using AdoptAPet.GCommon;
    using AdoptAPet.Services.Common.DTOs;
    using AdoptAPet.Services.Common.Errors;
    using AdoptAPet.Services.Common.Results;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    using Services.Common.Contracts;

    [Area("Admin")]
    [Authorize(Roles = ApplicationRoles.Administrator)]
    public class PetReportsController : Controller
    {
        private readonly IPetReportService petReportService;

        public PetReportsController(IPetReportService petReportService)
        {
            this.petReportService = petReportService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var result = await petReportService.GetPendingAsync();

            if (!result.IsSuccess)
            {
                TempData["ErrorMessage"] = result.ErrorMessage ?? "Unable to load pending reports.";

                return View(Array.Empty<PetReportDto>());
            }

            return View(result.Data ?? Array.Empty<PetReportDto>());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Dismiss(int reportId)
        {
            if (reportId <= 0)
            {
                return NotFound();
            }

            ServiceResult result = await petReportService.DismissAsync(reportId);

            if (!result.IsSuccess)
            {
                if (result.ErrorKey == ServiceErrorKeys.ReportNotFound)
                {
                    return NotFound();
                }

                TempData["ErrorMessage"] = result.ErrorMessage ?? "Unable to dismiss the report.";

                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = "The report has been dismissed successfully.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Resolve(int reportId)
        {
            if (reportId <= 0)
            {
                return NotFound();
            }

            ServiceResult result = await petReportService.ResolveAsync(reportId);

            if (!result.IsSuccess)
            {
                if (result.ErrorKey == ServiceErrorKeys.ReportNotFound)
                {
                    return NotFound();
                }

                TempData["ErrorMessage"] = result.ErrorMessage ?? "Unable to resolve the report.";

                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = "The report has been resolved and the pet listing has been hidden.";

            return RedirectToAction(nameof(Index));
        }
    }
}