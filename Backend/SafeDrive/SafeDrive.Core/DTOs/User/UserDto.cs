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
        DateTime? JoinedAt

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
        Stream? imageURL,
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
        Stream? imageURL,
        string password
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

}
