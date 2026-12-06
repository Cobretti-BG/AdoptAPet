namespace AdoptAPet.Services.Common.DTOs
{
    using AdoptAPet.Data.Models.Enums;

    public class PetSearchQueryDto
    {
        public string? SearchTerm { get; set; }

        public string? Location { get; set; }

        public PetGender? Gender { get; set; }

        public PetStatus? Status { get; set; }

        public int PageNumber { get; set; } = 1;

        public int PageSize { get; set; } = 10;
    }
}
