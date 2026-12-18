using System;
using System.Collections.Generic;
using System.Linq;

namespace Library.Utilities
{
    public static class PaginationExtensions
    {
        public static PagedResult<TViewModel> ToPagedResult<TEntity, TViewModel>(
            this IEnumerable<TEntity> source,
            int pageNumber,
            int pageSize,
            Func<TEntity, TViewModel> selector)
            where TViewModel : class
        {
            var list = source.ToList();
            int excludeRecords = (pageSize * pageNumber) - pageSize;

            var items = list
                .Skip(excludeRecords)
                .Take(pageSize)
                .Select(selector)
                .ToList();

            return new PagedResult<TViewModel>
            {
                Data = items,
                TotalItems = list.Count,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }
    }
}
