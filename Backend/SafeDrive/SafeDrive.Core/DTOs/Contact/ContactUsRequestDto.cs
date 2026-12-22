using System.ComponentModel.DataAnnotations;

namespace SafeDrive.Core.DTOs.Contact;

public class ContactUsRequestDto
{
    [Required]
    [StringLength(120, MinimumLength = 3)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    [StringLength(2000, MinimumLength = 10)]
    public string Message { get; set; } = string.Empty;
}