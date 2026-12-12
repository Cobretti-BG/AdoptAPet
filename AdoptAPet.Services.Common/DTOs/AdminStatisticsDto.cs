namespace AdoptAPet.Services.Common.DTOs
{
    public class AdminStatisticsDto
    {
        public int TotalPets { get; set; }

        public int AdoptedPets { get; set; }

        public int AvailablePets { get; set; }

        public int PendingRequests { get; set; }

        public int HiddenPets { get; set; }
    }
}