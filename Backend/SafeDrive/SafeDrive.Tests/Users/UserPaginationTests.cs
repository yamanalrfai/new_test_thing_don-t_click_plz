using SafeDrive.Core.Entities.User;
using SafeDrive.Infra.Queries;

namespace SafeDrive.Tests.Users;

public class UserPaginationTests
{
    private static IQueryable<User> Users() => Enumerable.Range(1, 5)
        .Select(id => new User { Id = id })
        .AsQueryable();

    [Fact]
    public void Apply_ReturnsRequestedPageInStableOrder()
    {
        var result = UserFilterQuery.Apply(Users(), null, null, null, null, false, 2, 2);
        Assert.Equal(new[] { 3, 4 }, result.Select(u => u.Id));
    }

    [Fact]
    public void Apply_ClampsInvalidPageValuesAndHandlesLargePageWithoutOverflow()
    {
        Assert.Equal(new[] { 1 }, UserFilterQuery.Apply(Users(), null, null, null, null, false, 0, 0).Select(u => u.Id));
        Assert.Empty(UserFilterQuery.Apply(Users(), null, null, null, null, false, int.MaxValue, 100));
    }

    [Fact]
    public void Apply_PageBeyondEndReturnsEmpty()
    {
        Assert.Empty(UserFilterQuery.Apply(Users(), null, null, null, null, false, 3, 2));
    }
}
