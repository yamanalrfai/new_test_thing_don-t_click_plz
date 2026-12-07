using SafeDrive.Core.Entities.User;
using SafeDrive.Infra.Queries;

namespace SafeDrive.Tests.Users;

public class UserSearchTests
{
    [Fact]
    public void Apply_SearchIsTrimmedCaseInsensitiveAndMatchesNameOrEmail()
    {
        var users = new[]
        {
            new User { Id = 1, FullName = "Yaman Ali", Email = "one@example.com" },
            new User { Id = 2, FullName = "Other", Email = "YAMAN@example.com" },
            new User { Id = 3, FullName = "Other", Email = "third@example.com" }
        }.AsQueryable();

        var result = UserFilterQuery.Apply(users, " yAmAn ", null, null, null, false, 1, 10).ToList();

        Assert.Equal(new[] { 1, 2 }, result.Select(u => u.Id));
    }

    [Fact]
    public void Apply_CombinesRoleAndActiveFiltersAndUsesSafeDefaultSort()
    {
        var users = new[]
        {
            new User { Id = 2, RoleId = 1, IsActive = true },
            new User { Id = 1, RoleId = 1, IsActive = true },
            new User { Id = 3, RoleId = 2, IsActive = true },
            new User { Id = 4, RoleId = 1, IsActive = false }
        }.AsQueryable();
        var result = UserFilterQuery.Apply(users, null, 1, true, "unsupported", false, 1, 10);
        Assert.Equal(new[] { 1, 2 }, result.Select(u => u.Id));
    }
}
