using SafeDrive.Core.Entities.User;

namespace SafeDrive.Infra.Queries;

public static class UserFilterQuery
{
    public static IQueryable<User> Apply(IQueryable<User> query, string? search, int? roleId, bool? isActive,
        string? sortBy, bool descending, int pageNumber, int pageSize)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(u => u.FullName.ToLower().Contains(term) || u.Email.ToLower().Contains(term));
        }
        if (roleId.HasValue) query = query.Where(u => u.RoleId == roleId.Value);
        if (isActive.HasValue) query = query.Where(u => u.IsActive == isActive.Value);

        var sort = sortBy?.Trim().ToLowerInvariant();
        query = (sort, descending) switch
        {
            ("fullname", false) => query.OrderBy(u => u.FullName).ThenBy(u => u.Id),
            ("fullname", true) => query.OrderByDescending(u => u.FullName).ThenBy(u => u.Id),
            ("email", false) => query.OrderBy(u => u.Email).ThenBy(u => u.Id),
            ("email", true) => query.OrderByDescending(u => u.Email).ThenBy(u => u.Id),
            ("joinedat", false) => query.OrderBy(u => u.JoinedAt).ThenBy(u => u.Id),
            ("joinedat", true) => query.OrderByDescending(u => u.JoinedAt).ThenBy(u => u.Id),
            ("currentscore", false) => query.OrderBy(u => u.CurrentScore).ThenBy(u => u.Id),
            ("currentscore", true) => query.OrderByDescending(u => u.CurrentScore).ThenBy(u => u.Id),
            (_, false) => query.OrderBy(u => u.Id),
            _ => query.OrderByDescending(u => u.Id)
        };

        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var offset = (int)Math.Min((long)(pageNumber - 1) * pageSize, int.MaxValue);
        return query.Skip(offset).Take(pageSize);
    }
}
