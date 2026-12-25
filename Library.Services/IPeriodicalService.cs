using Library.Utilities;
using Library.ViewModels;

namespace Library.Services
{
    public interface IPeriodicalService : ILibraryCatalogService<PeriodicalViewModel>
    {
        bool PeriodicalExists(string itemcode, string issn, string title);
        PagedResult<PeriodicalViewModel> GetAll(int pageNumber, int pageSize);
        PeriodicalViewModel GetPeriodicalById(int periodicalId);
        string InsertPeriodical(PeriodicalViewModel periodical);
        void UpdatePeriodical(PeriodicalViewModel periodical);
        void DeletePeriodical(int id);
        PagedResult<PeriodicalViewModel> GetPeriodicalByName(string name, int pageNumber, int pageSize);
        string GenerateNextPeriodicalCode();
    }
}