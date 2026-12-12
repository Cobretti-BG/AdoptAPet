namespace AdoptAPet.Web.Areas.Admin.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    using Services.Common;
    using Services.Common.DTOs;
    
    using ViewModels.Admin;
    
    using GCommon;

    [Area("Admin")]
    [Authorize(Roles = ApplicationRoles.Administrator)]
    public class HomeController : Controller
    {
        private readonly IAdminStatisticsService statisticsService;

        public HomeController(
            IAdminStatisticsService statisticsService)
        {
            this.statisticsService = statisticsService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            AdminStatisticsDto statistics = await statisticsService.GetStatisticsAsync();

            AdminDashboardViewModel viewModel =
                new AdminDashboardViewModel
                {
                    TotalPets = statistics.TotalPets,
                    AdoptedPets = statistics.AdoptedPets,
                    AvailablePets = statistics.AvailablePets,
                    PendingRequests = statistics.PendingRequests,
                    HiddenPets = statistics.HiddenPets
                };

            return View(viewModel);
        }
    }
}