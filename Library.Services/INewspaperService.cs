using Library.Utilities;
using Library.ViewModels;

namespace Library.Services
{
    public interface INewspaperService : ILibraryCatalogService<NewspaperViewModel>
    {
        PagedResult<NewspaperViewModel> GetAll(int pageNumber, int pageSize);
        NewspaperViewModel GetNewspaperById(int newspaperId);
        string InsertNewspaper(NewspaperViewModel newspaper);
        void UpdateNewspaper(NewspaperViewModel newspaper);
        void DeleteNewspaper(int id);
        PagedResult<NewspaperViewModel> GetNewspaperByName(string name, int pageNumber, int pageSize);
        string GenerateNextNewspaperCode();
    }
}