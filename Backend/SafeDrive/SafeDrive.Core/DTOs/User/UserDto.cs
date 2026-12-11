using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.DTOs.User
{
    public record UserResponseDto
        (
        int id,
        string fullName,
        string email,
        string phoneNumber,
        string? imageURL,
        string role,
        string status,
        string? LicenceNumber,
        DateTime? JoinedAtو,
        bool MustChangePassword = false

        );

    /// <summary>
    /// Represents a request to create a new user account.
    /// This operation is restricted to Admin users.
    /// </summary>
    public record CreateUserRequestDto
        (
        string fullName,
        string email,
        string password,
        string? imageURL,
        string role,
        string? licenceNumber,
        DateTime?joinedAt,
        string phoneNumber
        );


    public record EditUserRequestDto
        (
        string fullName,
        string email,
        string phoneNumber,
        string? imageURL
        );



    public record ChangeUserStatusDto
        (
        int userId,
        int statusId
        );

    public record ChangeUserRoleDto
        (
        int userId,
        string role
        );

    public record UploadUserImageDto
        (Stream? Content, 
        string? FileName, 
        long Length);
}
