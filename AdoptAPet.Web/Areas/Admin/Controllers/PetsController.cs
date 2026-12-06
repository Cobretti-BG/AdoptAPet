
namespace AdoptAPet.Web.Areas.Admin.Controllers
{
    using AdoptAPet.Services.Common.DTOs;
    using AdoptAPet.Services.Common.Results;
    using AdoptAPet.Web.ViewModels.Admin;
    using GCommon;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Services.Common.Contracts;

    [Area("Admin")]
    [Authorize(Roles = ApplicationRoles.Administrator)]
    public class PetsController : Controller
    {
        private readonly IPetService petService;

        public PetsController(IPetService petService)
        {
            this.petService = petService;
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
    }
}