using Library.Models;
using Library.Repositories.Interfaces;
using Library.Services;
using Library.ViewModels;
using Microsoft.AspNetCore.Identity;
using Moq;
using Xunit;

namespace Library.Tests
{
    public class ApplicationUserServiceTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
        private readonly Mock<RoleManager<IdentityRole>> _roleManagerMock;
        private readonly ApplicationUserService _service;

        public ApplicationUserServiceTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();

            var userStoreMock = new Mock<IUserStore<ApplicationUser>>();
            _userManagerMock = new Mock<UserManager<ApplicationUser>>(
                userStoreMock.Object, null!, null!, null!, null!, null!, null!, null!, null!);

            var roleStoreMock = new Mock<IRoleStore<IdentityRole>>();
            _roleManagerMock = new Mock<RoleManager<IdentityRole>>(
                roleStoreMock.Object, null!, null!, null!, null!, null!);



            _service = new ApplicationUserService(
                _unitOfWorkMock.Object,
                _userManagerMock.Object,
                _roleManagerMock.Object);
        }

        // 1. плохие данные (пользователь с таким id не найден)
        [Fact]
        public async Task UpdateApplicationUserAsync_WhenUserDoesNotExist_ThrowsException()
        {
            _userManagerMock.Setup(u => u.FindByIdAsync("missing-id"))
                .ReturnsAsync((ApplicationUser?)null);

            var vm = new ApplicationUserViewModel { Id = "missing-id", Email = "test@mail.com" };

            var ex = await Assert.ThrowsAsync<Exception>(() => _service.UpdateApplicationUserAsync(vm));
            Assert.Equal("User not found", ex.Message);
        }

        // 2. угадывание ошибок (email уже занят другим пользователем)
        [Fact]
        public async Task UpdateApplicationUserAsync_WhenEmailBelongsToAnotherUser_ThrowsException()
        {
            var currentUser = new ApplicationUser { Id = "user-1", Email = "old@mail.com" };
            var anotherUser = new ApplicationUser { Id = "user-2", Email = "taken@mail.com" };

            _userManagerMock.Setup(u => u.FindByIdAsync("user-1")).ReturnsAsync(currentUser);
            _userManagerMock.Setup(u => u.FindByEmailAsync("taken@mail.com")).ReturnsAsync(anotherUser);

            var vm = new ApplicationUserViewModel { Id = "user-1", Email = "taken@mail.com" };

            var ex = await Assert.ThrowsAsync<Exception>(() => _service.UpdateApplicationUserAsync(vm));
            Assert.Equal("Email is already in use.", ex.Message);
        }

        // 3. граничные значения (email принадлежит тому же самому пользователю)
        [Fact]
        public async Task UpdateApplicationUserAsync_WhenEmailBelongsToSameUser_UpdatesSuccessfully()
        {
            var user = new ApplicationUser { Id = "user-1", Email = "same@mail.com" };

            _userManagerMock.Setup(u => u.FindByIdAsync("user-1")).ReturnsAsync(user);
            _userManagerMock.Setup(u => u.FindByEmailAsync("same@mail.com")).ReturnsAsync(user);
            _userManagerMock.Setup(u => u.GetRolesAsync(user)).ReturnsAsync(new List<string> { "Member" });
            _userManagerMock.Setup(u => u.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);

            var vm = new ApplicationUserViewModel
            {
                Id = "user-1",
                Email = "same@mail.com",
                FullName = "Updated Name",
                UserRole = "Member",
                UserStatus = UserStatus.Active
            };

            var result = await _service.UpdateApplicationUserAsync(vm);

            Assert.True(result.Succeeded);
            Assert.Equal("Updated Name", user.FullName);
        }

        // 4. плохие данные (невалидное значение перечисления UserStatus -> fallback на Active)
        [Fact]
        public async Task UpdateApplicationUserAsync_WhenUserStatusIsUndefined_DefaultsToActive()
        {
            var user = new ApplicationUser { Id = "user-1", Email = "user@mail.com" };

            _userManagerMock.Setup(u => u.FindByIdAsync("user-1")).ReturnsAsync(user);
            _userManagerMock.Setup(u => u.FindByEmailAsync("user@mail.com")).ReturnsAsync((ApplicationUser?)null);
            _userManagerMock.Setup(u => u.GetRolesAsync(user)).ReturnsAsync(new List<string> { "Member" });
            _userManagerMock.Setup(u => u.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);

            var vm = new ApplicationUserViewModel
            {
                Id = "user-1",
                Email = "user@mail.com",
                UserRole = "Member",
                UserStatus = (UserStatus)999
            };

            await _service.UpdateApplicationUserAsync(vm);

            Assert.Equal(UserStatus.Active, user.UserStatus);
        }

        // эквивалентное разбиение (валидный статус Inactive сохраняется)
        [Fact]
        public async Task UpdateApplicationUserAsync_WhenUserStatusIsValidInactive_PreservesStatus()
        {
            var user = new ApplicationUser { Id = "user-1", Email = "user@mail.com" };

            _userManagerMock.Setup(u => u.FindByIdAsync("user-1")).ReturnsAsync(user);
            _userManagerMock.Setup(u => u.FindByEmailAsync("user@mail.com")).ReturnsAsync((ApplicationUser?)null);
            _userManagerMock.Setup(u => u.GetRolesAsync(user)).ReturnsAsync(new List<string> { "Member" });
            _userManagerMock.Setup(u => u.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);

            var vm = new ApplicationUserViewModel
            {
                Id = "user-1",
                Email = "user@mail.com",
                UserRole = "Member",
                UserStatus = UserStatus.Inactive
            };

            await _service.UpdateApplicationUserAsync(vm);

            Assert.Equal(UserStatus.Inactive, user.UserStatus);
        }

        // 6. покрытие ветвей (роль не менялась — методы смены ролей не вызываются)
        [Fact]
        public async Task UpdateApplicationUserAsync_WhenRoleIsUnchanged_DoesNotReassignRoles()
        {
            var user = new ApplicationUser { Id = "user-1", Email = "user@mail.com" };

            _userManagerMock.Setup(u => u.FindByIdAsync("user-1")).ReturnsAsync(user);
            _userManagerMock.Setup(u => u.FindByEmailAsync("user@mail.com")).ReturnsAsync((ApplicationUser?)null);
            _userManagerMock.Setup(u => u.GetRolesAsync(user)).ReturnsAsync(new List<string> { "Staff" });
            _userManagerMock.Setup(u => u.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);

            var vm = new ApplicationUserViewModel
            {
                Id = "user-1",
                Email = "user@mail.com",
                UserRole = "Staff",
                UserStatus = UserStatus.Active
            };

            await _service.UpdateApplicationUserAsync(vm);

            _userManagerMock.Verify(
                u => u.RemoveFromRolesAsync(It.IsAny<ApplicationUser>(), It.IsAny<IEnumerable<string>>()), Times.Never);
            _userManagerMock.Verify(u => u.AddToRoleAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()),
                Times.Never);
        }

        // 7. угадывание ошибок (попытка назначить несуществующую роль)
        [Fact]
        public async Task UpdateApplicationUserAsync_WhenNewRoleDoesNotExist_ThrowsException()
        {
            var user = new ApplicationUser { Id = "user-1", Email = "user@mail.com" };

            _userManagerMock.Setup(u => u.FindByIdAsync("user-1")).ReturnsAsync(user);
            _userManagerMock.Setup(u => u.FindByEmailAsync("user@mail.com")).ReturnsAsync((ApplicationUser?)null);
            _userManagerMock.Setup(u => u.GetRolesAsync(user)).ReturnsAsync(new List<string> { "Member" });
            _roleManagerMock.Setup(r => r.RoleExistsAsync("NonExistentRole")).ReturnsAsync(false);

            var vm = new ApplicationUserViewModel
            {
                Id = "user-1",
                Email = "user@mail.com",
                UserRole = "NonExistentRole",
                UserStatus = UserStatus.Active
            };

            var ex = await Assert.ThrowsAsync<Exception>(() => _service.UpdateApplicationUserAsync(vm));
            Assert.Equal("Assigned role does not exist.", ex.Message);
        }

        // 8. Приём Макконнелла: Хорошие данные и проверка взаимодействия (успешная смена роли с Member на Staff)
        [Fact]
        public async Task UpdateApplicationUserAsync_WhenNewValidRoleProvided_ReplacesOldRoleAndUpdatesUser()
        {
            var user = new ApplicationUser { Id = "user-1", Email = "user@mail.com" };
            var oldRoles = new List<string> { "Member" };

            _userManagerMock.Setup(u => u.FindByIdAsync("user-1")).ReturnsAsync(user);
            _userManagerMock.Setup(u => u.FindByEmailAsync("user@mail.com")).ReturnsAsync((ApplicationUser?)null);
            _userManagerMock.Setup(u => u.GetRolesAsync(user)).ReturnsAsync(oldRoles);
            _roleManagerMock.Setup(r => r.RoleExistsAsync("Staff")).ReturnsAsync(true);
            _userManagerMock.Setup(u => u.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);

            var vm = new ApplicationUserViewModel
            {
                Id = "user-1",
                Email = "new@mail.com",
                UserRole = "Staff",
                UserStatus = UserStatus.Active
            };

            var result = await _service.UpdateApplicationUserAsync(vm);

            Assert.True(result.Succeeded);
            Assert.Equal("new@mail.com", user.UserName);
            _userManagerMock.Verify(u => u.RemoveFromRolesAsync(user, oldRoles), Times.Once);
            _userManagerMock.Verify(u => u.AddToRoleAsync(user, "Staff"), Times.Once);
            _userManagerMock.Verify(u => u.UpdateAsync(user), Times.Once);
        }
    }
}