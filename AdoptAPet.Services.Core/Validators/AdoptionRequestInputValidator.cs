namespace AdoptAPet.Services.Core.Validators
{
    using Common.DTOs;
    using System.ComponentModel.DataAnnotations;
    using static Data.Common.EntityValidation.AdoptionRequest;

    internal static class AdoptionRequestInputValidator
    {
        public static string? Validate(CreateAdoptionRequestDto dto)
        {
            if (dto.PetId <= 0)
            {
                return "A valid pet must be selected.";
            }

            if (string.IsNullOrWhiteSpace(dto.Message))
            {
                return "An adoption request message is required.";
            }

            int messageLength = dto.Message.Trim().Length;

            if (messageLength < MessageMinLength)
            {
                return $"The adoption request message must be at least {MessageMinLength} characters long.";
            }

            if (messageLength > MessageMaxLength)
            {
                return $"The adoption request message cannot exceed {MessageMaxLength} characters.";
            }

            if (!dto.UseAccountPhoneNumber &&
                !string.IsNullOrWhiteSpace(dto.ContactPhoneNumber))
            {
                string phoneNumber = dto.ContactPhoneNumber.Trim();

                if (phoneNumber.Length > 30)
                {
                    return "The contact phone number cannot exceed 30 characters.";
                }

                if (!new PhoneAttribute().IsValid(phoneNumber))
                {
                    return "Please enter a valid contact phone number.";
                }
            }

            return null;
        }
    }
}
