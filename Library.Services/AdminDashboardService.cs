    using System.Globalization;
    using Library.Models;
    using Library.Repositories.Interfaces;
    using Library.Services;
    using Library.ViewModels;

    public class AdminDashboardService : IAdminDashboardService
    {
        private const int UpcomingEventsLimit = 5;
        private const string MemberRoleName = "Member";
        private const string StaffRoleName = "Staff";

        private readonly IUnitOfWork _unitOfWork;

        public AdminDashboardService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<AdminDashboardViewModel> GetDashboardDataAsync()
        {
            var users = _unitOfWork.GenericRepository<ApplicationUser>().GetAll().ToList();
            var items = _unitOfWork.GenericRepository<LibraryItem>().GetAll().ToList();
            var borrowings = _unitOfWork.GenericRepository<Borrowing>().GetAll().ToList();
            var upcomingEvents = GetUpcomingEvents(UpcomingEventsLimit);

            var viewModel = new AdminDashboardViewModel
            {
                TotalMembers = users.Count(u => u.UserRole == MemberRoleName),
                TotalStaff = users.Count(u => u.UserRole == StaffRoleName),
                TotalLibraryItems = items.Count,
                TotalBorrowedItems = borrowings.Count,
                UpcomingEventsCount = upcomingEvents.Count,
                UpcomingEvents = upcomingEvents,
                MonthlyBorrowings = GetMonthlyBorrowings(borrowings),
                LibraryItemDistribution = GetLibraryItemDistribution(items),
                OverdueReturnCount = borrowings.Count(b => b.DueDate < DateTime.Today && b.ReturnedDate == null)
            };

            return await Task.FromResult(viewModel);
        }

        private List<RecentEventViewModel> GetUpcomingEvents(int maxCount)
        {
            return _unitOfWork.GenericRepository<LibraryEvent>()
                .GetAll()
                .Where(e => e.StartDate >= DateTime.Today)
                .OrderBy(e => e.StartDate)
                .Take(maxCount)
                .Select(e => new RecentEventViewModel
                {
                    Id = e.Id,
                    Title = e.Title,
                    StartDate = e.StartDate
                })
                .ToList();
        }

        private static List<MonthlyBorrowingChartData> GetMonthlyBorrowings(IEnumerable<Borrowing> borrowings)
        {
            return borrowings
                .Where(b => b.BorrowedDate.Year == DateTime.Today.Year)
                .GroupBy(b => b.BorrowedDate.Month)
                .Select(g => new MonthlyBorrowingChartData
                {
                    Month = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(g.Key),
                    BorrowCount = g.Count()
                })
                .ToList();
        }

        private static List<LibraryItemDistributionData> GetLibraryItemDistribution(IEnumerable<LibraryItem> items)
        {
            return items
                .GroupBy(i => i.GetType().Name)
                .Select(g => new LibraryItemDistributionData
                {
                    ItemType = g.Key,
                    Count = g.Count()
                })
                .ToList();
        }
    }
