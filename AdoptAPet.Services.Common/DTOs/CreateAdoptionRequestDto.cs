namespace AdoptAPet.Services.Common.DTOs
{
    public class CreateAdoptionRequestDto
    {
        public int PetId { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}
