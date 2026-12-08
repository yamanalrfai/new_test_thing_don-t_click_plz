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

    [Theory]
    [InlineData("fullname", false, new[] { 2, 3, 1 })]
    [InlineData("email", true, new[] { 1, 3, 2 })]
    [InlineData("joinedat", true, new[] { 1, 3, 2 })]
    [InlineData("currentscore", false, new[] { 2, 3, 1 })]
    public void Apply_SortsBySupportedFields(string sortBy, bool descending, int[] expectedIds)
    {
        var baseDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var users = new[]
        {
            new User { Id = 1, FullName = "Zed", Email = "z@example.com", JoinedAt = baseDate.AddDays(3), CurrentScore = 90 },
            new User { Id = 2, FullName = "Amy", Email = "a@example.com", JoinedAt = baseDate.AddDays(1), CurrentScore = 10 },
            new User { Id = 3, FullName = "Mike", Email = "m@example.com", JoinedAt = baseDate.AddDays(2), CurrentScore = 50 }
        }.AsQueryable();

        var result = UserFilterQuery.Apply(users, null, null, null, sortBy, descending, 1, 10);

        Assert.Equal(expectedIds, result.Select(u => u.Id));
    }
}
