namespace SafeDrive.Infra.Storage;

// Backward-compatible name used by existing vehicle-image callers.
public sealed class ProfileImageStorage(string webRootPath) : ProfilePhotoStorage(webRootPath);
