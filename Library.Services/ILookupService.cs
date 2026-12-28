using Library.Utilities;

namespace Library.Services
{
    public interface ILookupService<TViewModel> where TViewModel : class
    {
        PagedResult<TViewModel> GetAll(int pageNumber, int pageSize);
        TViewModel GetById(int id);
        string Insert(TViewModel model);
        void Update(TViewModel model);
        void Delete(int id);
        Task<IEnumerable<TViewModel>> GetAllAsync();
    }
}