namespace AdoptAPet.Web.ViewModels.AdoptionRequests
{
    using System.ComponentModel.DataAnnotations;
    
    using static Data.Common.EntityValidation.AdoptionRequest;
    public class CreateAdoptionRequestViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid pet.")]
        public int PetId { get; set; }

        [Required]
        [StringLength(MessageMaxLength, MinimumLength = MessageMinLength, 
            ErrorMessage = "The {0} must be between {2} and {1} characters long.")]
        [Display(Name = "adoption request message")]
        public string Message { get; set; } = string.Empty;

        [Display(Name = "Use my account phone number")]
        public bool UseAccountPhoneNumber { get; set; }

        [Phone(ErrorMessage = "Please enter a valid contact phone number.")]
        [StringLength(30, ErrorMessage = "The contact phone number cannot exceed 30 characters.")]
        [Display(Name = "Contact phone number")]
        public string? ContactPhoneNumber { get; set; }
    }
}
