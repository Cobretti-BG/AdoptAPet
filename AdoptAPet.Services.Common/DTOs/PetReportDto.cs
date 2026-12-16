namespace AdoptAPet.Services.Common.DTOs
{
    using Data.Models.Enums;

    public class PetReportDto
    {
        public int Id { get; set; }

        public int PetId { get; set; }

        public string PetName { get; set; } = string.Empty;

        public string ReporterId { get; set; } = string.Empty;

        public PetReportReason Reason { get; set; }

        public string? Description { get; set; }

        public PetReportStatus Status { get; set; }

        public DateTime CreatedOn { get; set; }

        public DateTime? ReviewedOn { get; set; }
    }
}
