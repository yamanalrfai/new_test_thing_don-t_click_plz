
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums.User;
using SafeDrive.Core.Exceptions;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Repository;

namespace SafeDrive.Tests.Repository
{
    public class UserRepositoryTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly AppDbContext _context;
        private readonly UserRepository _repository;

        public UserRepositoryTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_connection)
                .Options;

            _context = new AppDbContext(options);

            _context.Database.EnsureCreated();
            _context.Roles.AddRange(
                new Role { Id = 1, Name = "Admin" },
                new Role { Id = 2, Name = "Driver" });
            _context.SaveChanges();

            _repository = new UserRepository(_context);
        }

        private User CreateUser(
            int id = 1,
            string email = "test@gmail.com",
            string fullName = "Test User",
            int roleId = 1,
            bool isActive = true)
        {
            return new User
            {
                Id = id,
                FullName = fullName,
                Email = email,
                PasswordHash = "hashedPassword",
                RoleId = roleId,
                IsActive = isActive,
                Status = isActive
                    ? UserStatus.Active
                    : UserStatus.Deactive,
                MustChangePassword = false,
                PhoneNumber = "0790000000",
                ImageURL = "image.png",
                CurrentScore = 100
            };
        }

        [Fact]
        public async Task GetUserByIdAsync_UserExists_ReturnsUser()
        {
            var user = CreateUser();

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var result = await _repository.GetUserByIdAsync(1);

            Assert.NotNull(result);
            Assert.Equal(1, result.Id);
            Assert.Equal("test@gmail.com", result.Email);
        }

        [Fact]
        public async Task GetUserByIdAsync_UserDoesNotExist_ReturnsNull()
        {
            var result = await _repository.GetUserByIdAsync(100);

            Assert.Null(result);
        }

        [Fact]
        public async Task GetUserByEmailAsync_EmailExists_ReturnsUser()
        {
            _context.Users.Add(CreateUser());
            await _context.SaveChangesAsync();

            var result = await _repository.GetUserByEmailAsync(
                "test@gmail.com");

            Assert.NotNull(result);
            Assert.Equal("test@gmail.com", result.Email);
        }

        [Fact]
        public async Task GetUserByEmailAsync_EmailDoesNotExist_ReturnsNull()
        {
            var result = await _repository.GetUserByEmailAsync(
                "unknown@gmail.com");

            Assert.Null(result);
        }

        [Fact]
        public async Task ChangePasswordAsync_ValidUser_ChangesPassword()
        {
            var user = CreateUser();
            user.MustChangePassword = true;

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var result = await _repository.ChangePasswordAsync(
                1, "newHashedPassword");

            _context.ChangeTracker.Clear();

            var updatedUser = await _context.Users.FindAsync(1);

            Assert.True(result);
            Assert.Equal("newHashedPassword", updatedUser!.PasswordHash);
            Assert.False(updatedUser.MustChangePassword);
        }

        [Fact]
        public async Task ChangePasswordAsync_UserDoesNotExist_ThrowsKeyNotFoundException()
        {
            await Assert.ThrowsAsync<NotFoundException>(
                () => _repository.ChangePasswordAsync(
                    100, "newPassword"));
        }

        [Fact]
        public async Task ChangeUserStatus_ActivateUser_UpdatesStatus()
        {
            _context.Users.Add(CreateUser(isActive: false));
            await _context.SaveChangesAsync();

            var result = await _repository.ChangeUserStatus(1, true);

            _context.ChangeTracker.Clear();

            var updatedUser = await _context.Users.FindAsync(1);

            Assert.True(result);
            Assert.True(updatedUser!.IsActive);
            Assert.Equal(UserStatus.Active, updatedUser.Status);
        }

        [Fact]
        public async Task ChangeUserStatus_DeactivateUser_UpdatesStatus()
        {
            _context.Users.Add(CreateUser(isActive: true));
            await _context.SaveChangesAsync();

            var result = await _repository.ChangeUserStatus(1, false);

            _context.ChangeTracker.Clear();

            var updatedUser = await _context.Users.FindAsync(1);

            Assert.True(result);
            Assert.False(updatedUser!.IsActive);
            Assert.Equal(UserStatus.Deactive, updatedUser.Status);
        }

        [Fact]
        public async Task ChangeUserStatus_UserDoesNotExist_ThrowsException()
        {
            await Assert.ThrowsAsync<NotFoundException>(
                () => _repository.ChangeUserStatus(100, true));
        }

        [Fact]
        public async Task DeleteUserByIdAsync_UserExists_DeletesUser()
        {
            _context.Users.Add(CreateUser());
            await _context.SaveChangesAsync();

            var result = await _repository.DeleteUserByIdAsync(1);

            _context.ChangeTracker.Clear();

            var deletedUser = await _context.Users.FindAsync(1);

            Assert.True(result);
            Assert.Null(deletedUser);
        }

        [Fact]
        public async Task DeleteUserByIdAsync_UserDoesNotExist_ThrowsException()
        {
            await Assert.ThrowsAsync<NotFoundException>(
                () => _repository.DeleteUserByIdAsync(100));
        }

        [Fact]
        public async Task EditProfileAsync_ValidUser_UpdatesProfile()
        {
            _context.Users.Add(CreateUser());
            await _context.SaveChangesAsync();

            var updatedUser = CreateUser(
                id: 1,
                email: "new@gmail.com",
                fullName: "Updated Name");

            updatedUser.PhoneNumber = "0781111111";
            updatedUser.ImageURL = "new-image.png";

            var result = await _repository.EditProfileAsync(updatedUser);

            _context.ChangeTracker.Clear();

            var user = await _context.Users.FindAsync(1);

            Assert.True(result);
            Assert.Equal("Updated Name", user!.FullName);
            Assert.Equal("new@gmail.com", user.Email);
            Assert.Equal("0781111111", user.PhoneNumber);
            Assert.Equal("new-image.png", user.ImageURL);
        }

        [Fact]
        public async Task EditProfileAsync_UserDoesNotExist_ThrowsException()
        {
            var user = CreateUser(id: 100);

            await Assert.ThrowsAsync<NotFoundException>(
                () => _repository.EditProfileAsync(user));
        }

        [Fact]
        public async Task EditProfileAsync_EmailBelongsToAnotherUser_ThrowsException()
        {
            _context.Users.AddRange(
                CreateUser(id: 1, email: "first@gmail.com"),
                CreateUser(id: 2, email: "second@gmail.com"));

            await _context.SaveChangesAsync();

            var updatedUser = CreateUser(
                id: 1,
                email: "second@gmail.com");

            await Assert.ThrowsAsync<ConflictException>(
                () => _repository.EditProfileAsync(updatedUser));
        }

        [Fact]
        public async Task IsEmailExist_EmailExists_ReturnsTrue()
        {
            _context.Users.Add(CreateUser());
            await _context.SaveChangesAsync();

            var result = await _repository.IsEmailExist(
                "test@gmail.com");

            Assert.True(result);
        }

        [Fact]
        public async Task IsEmailExist_EmailDoesNotExist_ReturnsFalse()
        {
            var result = await _repository.IsEmailExist(
                "unknown@gmail.com");

            Assert.False(result);
        }

        [Fact]
        public async Task IsEmailExist_ExcludeOwnId_ReturnsFalse()
        {
            _context.Users.Add(CreateUser(id: 1));
            await _context.SaveChangesAsync();

            var result = await _repository.IsEmailExist(
                "test@gmail.com", excludeId: 1);

            Assert.False(result);
        }

        [Fact]
        public async Task GetUsersByRoleAsync_RoleIdExists_ReturnsMatchingUsers()
        {
            _context.Users.AddRange(
                CreateUser(id: 1, roleId: 1),
                CreateUser(
                    id: 2,
                    email: "driver@gmail.com",
                    roleId: 2),
                CreateUser(
                    id: 3,
                    email: "admin@gmail.com",
                    roleId: 1));

            await _context.SaveChangesAsync();

            var result = await _repository.GetUsersByRoleAsync(1);

            Assert.Equal(2, result.Count);
            Assert.All(result, user =>
                Assert.Equal(1, user.RoleId));
        }

        [Fact]
        public async Task GetUsersByRoleAsync_RoleIdDoesNotExist_ReturnsEmptyList()
        {
            _context.Users.Add(CreateUser());
            await _context.SaveChangesAsync();

            var result = await _repository.GetUsersByRoleAsync(99);

            Assert.Empty(result);
        }

        [Fact]
        public async Task GetAllUsersAsync_NoFilters_ReturnsAllUsers()
        {
            _context.Users.AddRange(
                CreateUser(id: 1),
                CreateUser(id: 2, email: "user2@gmail.com"),
                CreateUser(id: 3, email: "user3@gmail.com"));

            await _context.SaveChangesAsync();

            var result = await _repository.GetAllUsersAsync(
                null, null, null, null, false, 1, 10);

            Assert.Equal(3, result.Count);
        }

        [Fact]
        public async Task GetAllUsersAsync_SearchByName_ReturnsMatchingUsers()
        {
            _context.Users.AddRange(
                CreateUser(id: 1, fullName: "Yazan Alrefai"),
                CreateUser(
                    id: 2,
                    email: "ahmad@gmail.com",
                    fullName: "Ahmad Ali"));

            await _context.SaveChangesAsync();

            var result = await _repository.GetAllUsersAsync(
                "Yazan", null, null, null, false, 1, 10);

            Assert.Single(result);
            Assert.Equal("Yazan Alrefai", result[0].FullName);
        }

        [Fact]
        public async Task GetAllUsersAsync_FilterByRole_ReturnsMatchingUsers()
        {
            _context.Users.AddRange(
                CreateUser(id: 1, roleId: 1),
                CreateUser(
                    id: 2,
                    email: "driver@gmail.com",
                    roleId: 2));

            await _context.SaveChangesAsync();

            var result = await _repository.GetAllUsersAsync(
                null, 2, null, null, false, 1, 10);

            Assert.Single(result);
            Assert.Equal(2, result[0].RoleId);
        }

        [Fact]
        public async Task GetAllUsersAsync_FilterByStatus_ReturnsActiveUsers()
        {
            _context.Users.AddRange(
                CreateUser(id: 1, isActive: true),
                CreateUser(
                    id: 2,
                    email: "inactive@gmail.com",
                    isActive: false));

            await _context.SaveChangesAsync();

            var result = await _repository.GetAllUsersAsync(
                null, null, true, null, false, 1, 10);

            Assert.Single(result);
            Assert.True(result[0].IsActive);
        }

        [Fact]
        public async Task GetAllUsersAsync_Pagination_ReturnsCorrectPage()
        {
            for (int i = 1; i <= 10; i++)
            {
                _context.Users.Add(CreateUser(
                    id: i,
                    email: $"user{i}@gmail.com"));
            }

            await _context.SaveChangesAsync();

            var result = await _repository.GetAllUsersAsync(
                null, null, null, null, false, 2, 3);

            Assert.Equal(3, result.Count);
            Assert.Equal(new[] { 4, 5, 6 },
                result.Select(u => u.Id).ToArray());
        }

        [Fact]
        public async Task GetAllUsersAsync_NegativePageNumber_UsesFirstPage()
        {
            _context.Users.AddRange(
                CreateUser(id: 1),
                CreateUser(id: 2, email: "user2@gmail.com"));

            await _context.SaveChangesAsync();

            var result = await _repository.GetAllUsersAsync(
                null, null, null, null, false, -5, 10);

            Assert.Equal(2, result.Count);
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }
    }
}
