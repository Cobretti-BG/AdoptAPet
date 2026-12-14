namespace AdoptAPet.Data.Models
{
    public class PetFavorite
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        public ApplicationUser User { get; set; } = null!;

        public int PetId { get; set; }

        public Pet Pet { get; set; } = null!;

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
    }
}
