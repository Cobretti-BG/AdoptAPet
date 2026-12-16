namespace AdoptAPet.Data.Models
{
    using Enums;

    public class PetReport
    {
        public int Id { get; set; }

        public int PetId { get; set; }

        public Pet Pet { get; set; } = null!;

        public string ReporterId { get; set; } = string.Empty;

        public ApplicationUser Reporter { get; set; } = null!;

        public PetReportReason Reason { get; set; }

        public string? Description { get; set; }

        public PetReportStatus Status { get; set; } = PetReportStatus.Pending;

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        public DateTime? ReviewedOn { get; set; }
    }
}
