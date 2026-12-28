using Library.Utilities;
using Library.ViewModels;

namespace Library.Services
{
    public interface ICountryService : ILookupService<CountryViewModel>
    {
        PagedResult<CountryViewModel> GetAll(int pageNumber, int pageSize);
        CountryViewModel GetCountryById(int CountryId);
        string InsertCountry(CountryViewModel country);
        void UpdateCountry(CountryViewModel country);
        void DeleteCountry(int id);
        Task<IEnumerable<CountryViewModel>> GetAllAsync();
    }
}