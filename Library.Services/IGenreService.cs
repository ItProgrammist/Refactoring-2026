using Library.Utilities;
using Library.ViewModels;

namespace Library.Services
{
    public interface IGenreService : ILookupService<GenreViewModel>
    {
        PagedResult<GenreViewModel> GetAll(int pageNumber, int pageSize);
        GenreViewModel GetGenreById(int GenreId);
        string InsertGenre(GenreViewModel genre);
        void UpdateGenre(GenreViewModel genre);
        void DeleteGenre(int id);
        Task<IEnumerable<GenreViewModel>> GetAllAsync();
    }
}