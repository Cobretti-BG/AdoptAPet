
namespace AdoptAPet.Web.Areas.Admin.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    using Services.Common.Contracts;
    using GCommon;
    using AdoptAPet.Services.Common.Results;
    using AdoptAPet.Services.Common.DTOs;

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
        public async Task<IActionResult> Index()
        {
            ServiceResult<IReadOnlyCollection<PetDto>> result = await petService.GetAllAsync();

            if (!result.IsSuccess)
            {
                return View("Error");
            }

            return View(result.Data);
        }
    }
}