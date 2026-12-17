namespace SafeDrive.Core.Service;

public interface ICurrentUserAccessor
{
    int? UserId { get; }
}
