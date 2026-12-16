using System.ComponentModel.DataAnnotations;

namespace AdoptAPet.Data.Models.Enums
{
    public enum PetReportReason
    {
        [Display(Name = "Misleading information")]
        MisleadingInformation = 0,


        [Display(Name = "Suspicious listing")]
        SuspiciousListing = 1,


        [Display(Name = "Inappropriate content")]
        InappropriateContent = 2,


        [Display(Name = "Other")]
        Other = 3
    }
}