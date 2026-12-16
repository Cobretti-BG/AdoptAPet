
namespace AdoptAPet.Web.ViewModels.PetReports
{
    using System.ComponentModel.DataAnnotations;

    using Data.Models.Enums;

    public class PetReportFormViewModel
    {
        public int PetId { get; set; }

        public string PetName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a reason.")]
        [Display(Name = "Reason for reporting")]
        [EnumDataType(typeof(PetReportReason), ErrorMessage = "Please select a valid report reason.")]
        public PetReportReason? Reason { get; set; }

        [StringLength(1000, ErrorMessage = "The description cannot exceed 1000 characters.")]
        [Display(Name = "Additional details (optional)")]
        public string? Description { get; set; }
    }
}