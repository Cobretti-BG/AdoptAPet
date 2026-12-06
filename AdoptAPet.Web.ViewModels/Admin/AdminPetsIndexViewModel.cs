namespace AdoptAPet.Web.ViewModels.Admin
{
    using AdoptAPet.Services.Common.DTOs;
    using AdoptAPet.Services.Common.Results;

    public class AdminPetsIndexViewModel
    {
        public PetSearchQueryDto Filters { get; set; }
            = new PetSearchQueryDto();

        public PagedResult<PetDto> Pets { get; set; }
            = new PagedResult<PetDto>();
    }
}
