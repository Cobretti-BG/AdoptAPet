namespace AdoptAPet.Services.Common.DTOs
{
    using Data.Models.Enums;

    public class CreatePetReportDto
    {
        public int PetId { get; set; }

        public PetReportReason Reason { get; set; }

        public string? Description { get; set; }
    }
}