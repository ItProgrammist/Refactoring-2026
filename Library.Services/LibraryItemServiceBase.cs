using Library.Models;
using Library.Repositories.Interfaces;
using Library.Utilities;

namespace Library.Services
{
    public abstract class LibraryItemServiceBase<TEntity, TViewModel>
        where TEntity : LibraryItem
        where TViewModel : class
    {
        protected readonly IUnitOfWork _unitOfWork;
        protected abstract string CodePrefix { get; }
        protected abstract string DefaultIncludeProperties { get; }

        protected LibraryItemServiceBase(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        protected abstract TViewModel MapToViewModel(TEntity entity);

        public PagedResult<TViewModel> GetAll(int pageNumber, int pageSize)
        {
            return _unitOfWork.GenericRepository<TEntity>()
                .GetAll(includeProperties: DefaultIncludeProperties)
                .ToPagedResult(pageNumber, pageSize, MapToViewModel);
        }

        public TViewModel GetById(int id)
        {
            var model = _unitOfWork.GenericRepository<TEntity>().GetById(id);
            return MapToViewModel(model);
        }

        public void Delete(int id)
        {
            var model = _unitOfWork.GenericRepository<TEntity>().GetById(id);
            if (model != null)
            {
                _unitOfWork.GenericRepository<TEntity>().Delete(model);
                _unitOfWork.Save();
            }
        }

        public string GenerateNextCode()
        {
            var lastItem = _unitOfWork.GenericRepository<TEntity>()
                .GetAll()
                .OrderByDescending(e => e.Id)
                .FirstOrDefault();

            return ItemCodeGenerator.GenerateNextCode(lastItem?.ItemCode, CodePrefix);
        }
    }
}