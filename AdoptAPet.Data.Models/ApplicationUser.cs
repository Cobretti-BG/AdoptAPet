namespace AdoptAPet.Data.Models
{
    using Microsoft.AspNetCore.Identity;
    public class ApplicationUser : IdentityUser
    {
        public string? FirstName { get; set; }

        public string? LastName { get; set; }

        public ICollection<Pet> Pets { get; set; }
            = new List<Pet>();

        public ICollection<AdoptionRequest> AdoptionRequests { get; set; }
            = new List<AdoptionRequest>();

        public ICollection<PetFavorite> Favorites { get; set; }
            = new List<PetFavorite>();

        public ICollection<PetReport> SubmittedReports { get; set; }
            = new List<PetReport>();
    }
}