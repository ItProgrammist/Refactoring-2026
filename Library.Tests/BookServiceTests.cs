using Library.Models;
using Library.Repositories.Interfaces;
using Library.Services;
using Library.ViewModels;
using Moq;
using Xunit;

namespace Library.Tests
{
    public class BookServiceTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Mock<IGenericRepository<Book>> _bookRepoMock;
        private readonly Mock<IGenericRepository<ItemCopy>> _itemCopyRepoMock;
        private readonly BookService _bookService;

        public BookServiceTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _bookRepoMock = new Mock<IGenericRepository<Book>>();
            _itemCopyRepoMock = new Mock<IGenericRepository<ItemCopy>>();

            _unitOfWorkMock.Setup(u => u.GenericRepository<Book>()).Returns(_bookRepoMock.Object);
            _unitOfWorkMock.Setup(u => u.GenericRepository<ItemCopy>()).Returns(_itemCopyRepoMock.Object);

            _bookService = new BookService(_unitOfWorkMock.Object);
        }

        // граничные значения (пустая база — первый элемент)
        [Fact]
        public void GenerateNextBookCode_WhenDatabaseIsEmpty_ReturnsFirstBookCode()
        {
            _bookRepoMock.Setup(r => r.GetAll()).Returns(new List<Book>().AsQueryable());

            var result = _bookService.GenerateNextBookCode();

            Assert.Equal("ITD-BK-00001", result);
        }

        // эквивалентное разбиение (стандартный валидный код)
        [Fact]
        public void GenerateNextBookCode_WhenValidLastBookExists_IncrementsNumberByOne()
        {
            var books = new List<Book>
            {
                new Book { Id = 1, ItemCode = "ITD-BK-00041" }
            };
            _bookRepoMock.Setup(r => r.GetAll()).Returns(books.AsQueryable());

            var result = _bookService.GenerateNextBookCode();

            Assert.Equal("ITD-BK-00042", result);
        }

        // граничные значения (переход через разряд 99 -> 100)
        [Fact]
        public void GenerateNextBookCode_WhenNumberCrossesDigitBoundary_FormatsWithFiveDigits()
        {
            var books = new List<Book>
            {
                new Book { Id = 5, ItemCode = "ITD-BK-00099" }
            };
            _bookRepoMock.Setup(r => r.GetAll()).Returns(books.AsQueryable());

            var result = _bookService.GenerateNextBookCode();

            Assert.Equal("ITD-BK-00100", result);
        }

        // плохие данные (ItemCode == null)
        [Fact]
        public void GenerateNextBookCode_WhenLastBookCodeIsNull_StartsFromOne()
        {
            var books = new List<Book>
            {
                new Book { Id = 10, ItemCode = null! }
            };
            _bookRepoMock.Setup(r => r.GetAll()).Returns(books.AsQueryable());

            var result = _bookService.GenerateNextBookCode();

            Assert.Equal("ITD-BK-00001", result);
        }

        // плохие данные (некорректный формат строки)
        [Fact]
        public void GenerateNextBookCode_WhenLastBookCodeHasInvalidFormat_StartsFromOne()
        {
            var books = new List<Book>
            {
                new Book { Id = 3, ItemCode = "INVALID-CODE-999" }
            };
            _bookRepoMock.Setup(r => r.GetAll()).Returns(books.AsQueryable());

            var result = _bookService.GenerateNextBookCode();

            Assert.Equal("ITD-BK-00001", result);
        }

        // хрошие данные (выбор записи с максимальным Id)
        [Fact]
        public void GenerateNextBookCode_WithMultipleBooks_UsesBookWithHighestId()
        {
            var books = new List<Book>
            {
                new Book { Id = 1, ItemCode = "ITD-BK-00001" },
                new Book { Id = 15, ItemCode = "ITD-BK-00015" },
                new Book { Id = 7, ItemCode = "ITD-BK-00007" }
            };
            _bookRepoMock.Setup(r => r.GetAll()).Returns(books.AsQueryable());

            var result = _bookService.GenerateNextBookCode();

            Assert.Equal("ITD-BK-00016", result);
        }

        // угадывание ошибок (дубликат книги по Title и ISBN)
        [Fact]
        public void InsertBook_WhenBookWithSameTitleAndIsbnExists_ReturnsFailureResult()
        {
            var existing = new List<Book>
            {
                new Book { Id = 1, Title = "Clean Code", ISBN = "978-0132350884" }
            };
            _bookRepoMock.Setup(r => r.GetAll()).Returns(existing.AsQueryable());

            var vm = new BookViewModel { Title = "Clean Code", ISBN = "978-0132350884" };
            var result = _bookService.InsertBook(vm);

            Assert.False(result.Success);
            Assert.Equal("Book already exists.", result.Message);
            _bookRepoMock.Verify(r => r.Add(It.IsAny<Book>()), Times.Never);
        }

        // граничные значения (NumberOfCopies <= 0 создаёт 1 копию по умолчанию)
        [Fact]
        public void InsertBook_WhenNumberOfCopiesIsZero_CreatesSingleDefaultCopy()
        {
            _bookRepoMock.Setup(r => r.GetAll()).Returns(new List<Book>().AsQueryable());

            var vm = new BookViewModel
            {
                Title = "Refactoring",
                ISBN = "978-0134757599",
                NumberOfCopies = 0,
                ShelfLocation = null!
            };

            var result = _bookService.InsertBook(vm);

            Assert.True(result.Success);
            _itemCopyRepoMock.Verify(r => r.Add(It.Is<ItemCopy>(c =>
                c.ItemCopyCode == "ITD-BK-00001-1" &&
                c.ShelfLocation == "Default Shelf" &&
                c.Available)), Times.Once);
        }

        // проверка взаимодействия (мок-объекты и создание нескольких копий)
        [Fact]
        public void InsertBook_WhenValidNewBookWithThreeCopies_AddsBookAndThreeCopies()
        {
            _bookRepoMock.Setup(r => r.GetAll()).Returns(new List<Book>().AsQueryable());

            var vm = new BookViewModel
            {
                Title = "Code Complete",
                ISBN = "978-0735619678",
                NumberOfCopies = 3,
                ShelfLocation = "A-12"
            };

            var result = _bookService.InsertBook(vm);

            Assert.True(result.Success);
            _bookRepoMock.Verify(r => r.Add(It.Is<Book>(b => b.ItemCode == "ITD-BK-00001")), Times.Once);
            _itemCopyRepoMock.Verify(r => r.Add(It.IsAny<ItemCopy>()), Times.Exactly(3));
            _unitOfWorkMock.Verify(u => u.Save(), Times.Exactly(2));
        }
    }
}
