using Library.Models;
using Library.Repositories.Interfaces;
using Library.Services;
using Library.ViewModels;
using Moq;
using Xunit;

namespace Library.Tests
{
    public class BorrowingServiceTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Mock<IGenericRepository<Borrowing>> _borrowingRepoMock;
        private readonly Mock<IGenericRepository<ItemCopy>> _itemCopyRepoMock;
        private readonly Mock<IGenericRepository<Fine>> _fineRepoMock;
        private readonly BorrowingService _service;

        public BorrowingServiceTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _borrowingRepoMock = new Mock<IGenericRepository<Borrowing>>();
            _itemCopyRepoMock = new Mock<IGenericRepository<ItemCopy>>();
            _fineRepoMock = new Mock<IGenericRepository<Fine>>();

            _unitOfWorkMock.Setup(u => u.GenericRepository<Borrowing>()).Returns(_borrowingRepoMock.Object);
            _unitOfWorkMock.Setup(u => u.GenericRepository<ItemCopy>()).Returns(_itemCopyRepoMock.Object);
            _unitOfWorkMock.Setup(u => u.GenericRepository<Fine>()).Returns(_fineRepoMock.Object);

            _service = new BorrowingService(_unitOfWorkMock.Object);
        }

        // 1. плохие данные (несущетвующий id выдачи)
        [Fact]
        public async Task ReturnItemAsync_WhenBorrowingNotFound_ReturnsInvalidMessage()
        {
            _borrowingRepoMock
                .Setup(r => r.GetAll(null, null, "ItemCopy"))
                .Returns(new List<Borrowing>());

            var result = await _service.ReturnItemAsync(999);

            Assert.Equal("Invalid or already returned borrowing record.", result);
            _fineRepoMock.Verify(r => r.Add(It.IsAny<Fine>()), Times.Never);
        }

        // 2. угадывание ошибок (книга уже была возвращена ранее)
        [Fact]
        public async Task ReturnItemAsync_WhenAlreadyReturned_ReturnsInvalidMessage()
        {
            var borrowing = new Borrowing
            {
                Id = 1,
                ReturnedDate = DateTime.Now.AddDays(-1),
                DueDate = DateTime.Now.AddDays(2),
                ItemCopy = new ItemCopy { Id = 10, Available = true }
            };

            _borrowingRepoMock
                .Setup(r => r.GetAll(null, null, "ItemCopy"))
                .Returns(new List<Borrowing> { borrowing });

            var result = await _service.ReturnItemAsync(1);

            Assert.Equal("Invalid or already returned borrowing record.", result);
            _unitOfWorkMock.Verify(u => u.SaveAsync(), Times.Never);
        }

        // 3.хорошие данные (возврат в срок — без штрафа + статус Returned)
        [Fact]
        public async Task ReturnItemAsync_WhenReturnedOnTime_SetsStatusReturnedAndNoFine()
        {
            var itemCopy = new ItemCopy { Id = 10, Available = false };
            var borrowing = new Borrowing
            {
                Id = 2,
                DueDate = DateTime.Now.AddDays(3),
                ReturnedDate = null,
                ItemCopy = itemCopy
            };

            _borrowingRepoMock
                .Setup(r => r.GetAll(null, null, "ItemCopy"))
                .Returns(new List<Borrowing> { borrowing });

            var result = await _service.ReturnItemAsync(2);

            Assert.Equal("Book returned successfully.", result);
            Assert.Equal(BorrowedStatus.Returned, borrowing.BorrowedStatus);
            Assert.True(itemCopy.Available);
            _fineRepoMock.Verify(r => r.Add(It.IsAny<Fine>()), Times.Never);
            _unitOfWorkMock.Verify(u => u.SaveAsync(), Times.Once);
        }

        // 4.граничные значения (просрочка ровно на 5 дней + штраф 50)
        [Fact]
        public async Task ReturnItemAsync_WhenOverdueByFiveDays_CreatesFineWithAmount50()
        {
            var itemCopy = new ItemCopy { Id = 11, Available = false };
            var borrowing = new Borrowing
            {
                Id = 3,
                DueDate = DateTime.Now.AddDays(-5),
                ReturnedDate = null,
                ItemCopy = itemCopy
            };

            _borrowingRepoMock
                .Setup(r => r.GetAll(null, null, "ItemCopy"))
                .Returns(new List<Borrowing> { borrowing });

            var result = await _service.ReturnItemAsync(3);

            Assert.Equal("Book returned successfully.", result);
            Assert.Equal(BorrowedStatus.Overdue, borrowing.BorrowedStatus);
            Assert.True(itemCopy.Available);
            _fineRepoMock.Verify(r => r.Add(It.Is<Fine>(f =>
                f.BorrowingId == 3 &&
                f.Amount == 50m &&
                !f.IsPaid)), Times.Once);
        }

        // 5.граничные значения (просрочка на 1 день + минимальный штраф 10)
        [Fact]
        public async Task ReturnItemAsync_WhenOverdueByOneDay_CreatesMinimumFineOf10()
        {
            var borrowing = new Borrowing
            {
                Id = 4,
                DueDate = DateTime.Now.AddDays(-1).AddMinutes(-5),
                ReturnedDate = null,
                ItemCopy = new ItemCopy { Id = 12, Available = false }
            };

            _borrowingRepoMock
                .Setup(r => r.GetAll(null, null, "ItemCopy"))
                .Returns(new List<Borrowing> { borrowing });

            await _service.ReturnItemAsync(4);

            _fineRepoMock.Verify(r => r.Add(It.Is<Fine>(f => f.Amount == 10m)), Times.Once);
        }

        // 6.плохие данные (выдача несуществующего экземпляра книги)
        [Fact]
        public void InsertBorrowing_WhenItemCopyDoesNotExist_ReturnsInvalidMessage()
        {
            _itemCopyRepoMock.Setup(r => r.GetById(77)).Returns((ItemCopy)null!);

            var vm = new BorrowingViewModel { ItemCopyId = 77 };
            var result = _service.InsertBorrowing(vm);

            Assert.Equal("Invalid ItemCopy selected.", result);
            _borrowingRepoMock.Verify(r => r.Add(It.IsAny<Borrowing>()), Times.Never);
        }

        // 7.угадывание ошибок (попытка выдать уже занятый экземпляр ниги)
        [Fact]
        public void InsertBorrowing_WhenItemCopyIsUnavailable_ReturnsNotAvailableMessage()
        {
            var copy = new ItemCopy { Id = 5, Available = false };
            _itemCopyRepoMock.Setup(r => r.GetById(5)).Returns(copy);

            var vm = new BorrowingViewModel { ItemCopyId = 5 };
            var result = _service.InsertBorrowing(vm);

            Assert.Equal("This item is not available.", result);
            _unitOfWorkMock.Verify(u => u.Save(), Times.Never);
        }

        // 8.эквивалентное разбиение (успешная выдача доступного экземпляра)
        [Fact]
        public void InsertBorrowing_WhenItemCopyIsAvailable_MarksUnavailableAndSaves()
        {
            var copy = new ItemCopy { Id = 6, Available = true };
            _itemCopyRepoMock.Setup(r => r.GetById(6)).Returns(copy);

            var vm = new BorrowingViewModel
            {
                UserId = "user-1",
                ItemCopyId = 6,
                BorrowedDate = DateTime.Today,
                DueDate = DateTime.Today.AddDays(14),
                BorrowedStatus = BorrowedStatus.Borrowed
            };

            var result = _service.InsertBorrowing(vm);

            Assert.Equal("Borrowing created successfully.", result);
            Assert.False(copy.Available);
            _borrowingRepoMock.Verify(r => r.Add(It.Is<Borrowing>(b => b.ItemCopyId == 6 && b.UserId == "user-1")), Times.Once);
            _itemCopyRepoMock.Verify(r => r.Update(copy), Times.Once);
            _unitOfWorkMock.Verify(u => u.Save(), Times.Once);
        }
    }
}
