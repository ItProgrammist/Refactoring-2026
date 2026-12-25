using Library.Utilities;

namespace Library.Services
{
    public interface ILibraryCatalogService<TViewModel> where TViewModel : class
    {
        PagedResult<TViewModel> GetAll(int pageNumber, int pageSize);
        TViewModel GetById(int id);
        string Insert(TViewModel model);
        void Update(TViewModel model);
        void Delete(int id);
        PagedResult<TViewModel> SearchByName(string name, int pageNumber, int pageSize);
        string GenerateNextCode();
    }
}