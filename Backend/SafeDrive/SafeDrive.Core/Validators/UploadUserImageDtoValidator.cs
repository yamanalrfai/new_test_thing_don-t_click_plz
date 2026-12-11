using FluentValidation;
using SafeDrive.Core.DTOs.User;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Validators
{
    public sealed class UploadUserImageDtoValidator : AbstractValidator<UploadUserImageDto>
    {
        public UploadUserImageDtoValidator()
        {
            RuleFor(x => x.Content).NotNull().Must(s => s?.CanRead == true)
                .WithMessage("A readable image stream is required.");
            RuleFor(x => x.FileName).NotEmpty()
                .Must(name => new[] { ".jpg", ".jpeg", ".png", ".webp" }
                    .Contains(Path.GetExtension(name ?? string.Empty).ToLowerInvariant()))
                .WithMessage("Only jpg, jpeg, png and webp are supported.");
            RuleFor(x => x.Length).InclusiveBetween(1L, 2L * 1024 * 1024)
                .WithMessage("Image must be between 1 byte and 2 MB.");
        }
    }
}
