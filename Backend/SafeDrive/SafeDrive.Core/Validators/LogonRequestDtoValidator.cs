using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;
using static SafeDrive.Core.DTOs.Auth.LoginDto;

namespace SafeDrive.Core.Validators
{
    public sealed class LogonRequestDtoValidator : AbstractValidator<LogonRequestDto>
    {
        public LogonRequestDtoValidator()
        {
            RuleFor(x => x.email).NotEmpty().EmailAddress();
            RuleFor(x => x.password).NotEmpty();
        }
    }
}
