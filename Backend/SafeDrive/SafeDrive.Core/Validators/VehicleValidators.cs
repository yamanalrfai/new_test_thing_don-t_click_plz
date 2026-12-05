using FluentValidation;
using SafeDrive.Core.DTOs.Vehicles;

namespace SafeDrive.Core.Validators;

public class CreateVehicleDtoValidator : AbstractValidator<CreateVehicleDto>
{
    public CreateVehicleDtoValidator()
    {
        RuleFor(x => x.PlateNumber).Cascade(CascadeMode.Stop)
           .NotEmpty().WithMessage("Plate number is required.")
           .Must(value => value.Trim().Length <= 20)
           .WithMessage("Plate number must not exceed 20 characters.");


        RuleFor(x => x.Model).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Model is required.")
            .Must(value => value.Trim().Length <= 100)
            .WithMessage("Model must not exceed 100 characters.");


        RuleFor(x => x.Type).IsInEnum()
            .WithMessage("Vehicle type must be Car, Truck, or Van.");


        RuleFor(x => x.Year).InclusiveBetween(1990, DateTime.UtcNow.Year + 1)
            .WithMessage("Vehicle year is outside the allowed range.");


        RuleFor(x => x.PhotoUrl).Must(url => url is null ||
        (url.StartsWith("/images/vehicles/") &&!url.Contains("..")))
        .WithMessage("PhotoUrl must come from the upload endpoint.");
    }
}

public class UpdateVehicleDtoValidator : AbstractValidator<UpdateVehicleDto>
{
    public UpdateVehicleDtoValidator()
    {
        RuleFor(x => x.PlateNumber).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Plate number is required.")
            .Must(value => value.Trim().Length <= 20)
            .WithMessage("Plate number must not exceed 20 characters.");


        RuleFor(x => x.Model).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Model is required.")
            .Must(value => value.Trim().Length <= 100)
            .WithMessage("Model must not exceed 100 characters.");

        RuleFor(x => x.Type).IsInEnum()
            .WithMessage("Vehicle type must be Car, Truck, or Van.");

        RuleFor(x => x.Year).InclusiveBetween(1990, DateTime.UtcNow.Year + 1)
            .WithMessage("Vehicle year is outside the allowed range.");

        RuleFor(x => x.PhotoUrl).Must(url => url is null ||
        (url.StartsWith("/images/vehicles/") && !url.Contains("..")))
       .WithMessage("PhotoUrl must come from the upload endpoint.");
    }
}