namespace AdoptAPet.Web.ViewModels.Pets
{
    using AdoptAPet.Services.Common.DTOs;
    using AdoptAPet.Services.Common.Results;

    public class PetSearchViewModel
    {
        public PetSearchQueryDto Filters { get; set; }
            = new PetSearchQueryDto();

        public PagedResult<PetListingViewModel> Pets { get; set; }
            = new PagedResult<PetListingViewModel>();
    }
}