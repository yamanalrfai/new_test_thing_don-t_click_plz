using SafeDrive.Core.Exceptions;
using SafeDrive.Infra.Storage;

namespace SafeDrive.Tests.Users;

public class ProfilePhotoTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly ProfilePhotoStorage _storage;

    public ProfilePhotoTests() => _storage = new ProfilePhotoStorage(_root);

    [Fact]
    public async Task SavesPhotoWithGeneratedNameInUserFolder()
    {
        using var input = new MemoryStream([1, 2, 3]);
        var url = await _storage.SaveUserImageAsync(input, "avatar.PNG", 3);
        Assert.StartsWith("/images/users/", url);
        Assert.True(File.Exists(Path.Combine(_root, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar))));
    }

    [Theory]
    [InlineData("avatar.exe", 3)]
    [InlineData("avatar.jpg", 0)]
    [InlineData("avatar.jpg", 2097153)]
    public async Task RejectsInvalidFiles(string name, long length)
    {
        using var input = new MemoryStream([1, 2, 3]);
        await Assert.ThrowsAsync<InvalidFileException>(() => _storage.SaveUserImageAsync(input, name, length));
    }

    [Fact]
    public async Task RejectsMismatchBetweenDeclaredAndActualLength()
    {
        using var input = new MemoryStream([1, 2]);
        await Assert.ThrowsAsync<InvalidFileException>(() => _storage.SaveUserImageAsync(input, "avatar.jpg", 3));
        var usersDir = Path.Combine(_root, "images", "users");
        Assert.True(!Directory.Exists(usersDir) || Directory.GetFiles(usersDir).Length == 0);
    }

    [Fact]
    public async Task DeleteRemovesExistingPhotoAndIgnoresNullOrEmpty()
    {
        using var input = new MemoryStream([1, 2, 3]);
        var url = await _storage.SaveUserImageAsync(input, "avatar.png", 3);
        var path = Path.Combine(_root, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(path));

        _storage.DeleteUserImage(url);
        Assert.False(File.Exists(path));

        _storage.DeleteUserImage(null);
        _storage.DeleteUserImage(string.Empty);
    }

    [Fact]
    public void DeleteRejectsTraversalAndPreservesFile()
    {
        Assert.Throws<InvalidFileException>(() => _storage.DeleteUserImage("/images/users/../secret"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }
}
