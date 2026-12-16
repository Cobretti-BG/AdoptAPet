namespace AdoptAPet.Services.Common.Errors
{
    public static class ServiceErrorKeys
    {
        public const string PetNotFound = "PetNotFound";
        public const string RequestNotFound = "RequestNotFound";
        public const string Unauthorized = "Unauthorized";
        public const string UserNotAuthenticated = "UserNotAuthenticated";
        public const string InvalidRequestId = "InvalidRequestId";
        public const string ValidationFailed = "ValidationFailed";
        public const string CannotAdoptOwnPet = "CannotAdoptOwnPet";
        public const string PetNotAvailable = "PetNotAvailable";
        public const string UserNotFound = "UserNotFound";
        public const string PetHasAdoptionRequests = "PetHasAdoptionRequests";
        public const string DuplicateRequest = "DuplicateRequest";
        public const string InvalidPetId = "InvalidPetId";
        public const string RequestNotPending = "RequestNotPending";
        public const string PetAlreadyHidden = "PetAlreadyHidden";
        public const string PetNotHidden = "PetNotHidden";
        public const string PetCannotBeHidden = "PetCannotBeHidden";
        public const string ConcurrencyConflict = "ConcurrencyConflict";
        public const string FavoriteAlreadyExists = "FavoriteAlreadyExists";
        public const string FavoriteNotFound = "FavoriteNotFound";
        public const string ReportAlreadyPending = "ReportAlreadyPending";
        public const string ReportNotFound = "ReportNotFound";
        public const string ReportAlreadyReviewed = "ReportAlreadyReviewed";
        public const string CannotReportOwnPet = "CannotReportOwnPet";
    }
}