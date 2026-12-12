namespace AdoptAPet.Web.ViewModels.Admin
{
    public class AdminDashboardViewModel
    {
        public int TotalPets { get; set; }

        public int AdoptedPets { get; set; }

        public int AvailablePets { get; set; }

        public int PendingRequests { get; set; }

        public int HiddenPets { get; set; }
    }
}