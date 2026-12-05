
using FluentValidation;
using SafeDrive.Core.DTOs.Vehicles;

namespace SafeDrive.Core.Validators;

// Create Vehicle Validator
public class CreateVehicleDtoValidator
    : AbstractValidator<CreateVehicleDto>
{
    public CreateVehicleDtoValidator()
    {
        RuleFor(x => x.PlateNumber)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Plate number is required.")
            .Must(value => value.Trim().Length <= 20)
            .WithMessage("Plate number must not exceed 20 characters.");

        RuleFor(x => x.Model)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Model is required.")
            .Must(value => value.Trim().Length <= 100)
            .WithMessage("Model must not exceed 100 characters.");

        RuleFor(x => x.Type)
            .IsInEnum()
            .WithMessage("Vehicle type must be Car, Truck, or Van.");

        RuleFor(x => x.Year)
            .InclusiveBetween(1990, DateTime.UtcNow.Year + 1)
            .WithMessage("Vehicle year is outside the allowed range.");

        RuleFor(x => x.PhotoUrl)
            .Null()
            .WithMessage(
                "Upload the vehicle image using the image endpoint.");
    }
}

// Update Vehicle Validator
public class UpdateVehicleDtoValidator
    : AbstractValidator<UpdateVehicleDto>
{
    public UpdateVehicleDtoValidator()
    {
        RuleFor(x => x.PlateNumber)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Plate number is required.")
            .Must(value => value.Trim().Length <= 20)
            .WithMessage("Plate number must not exceed 20 characters.");

        RuleFor(x => x.Model)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Model is required.")
            .Must(value => value.Trim().Length <= 100)
            .WithMessage("Model must not exceed 100 characters.");

        RuleFor(x => x.Type)
            .IsInEnum()
            .WithMessage("Vehicle type must be Car, Truck, or Van.");

        RuleFor(x => x.Year)
            .InclusiveBetween(1990, DateTime.UtcNow.Year + 1)
            .WithMessage("Vehicle year is outside the allowed range.");

        RuleFor(x => x.PhotoUrl)
            .Null()
            .WithMessage(
                "Upload the vehicle image using the image endpoint.");
    }
}

// Upload Vehicle Image Validator
public class UploadVehicleImageDtoValidator
    : AbstractValidator<UploadVehicleImageDto>
{
    public UploadVehicleImageDtoValidator()
    {
        RuleFor(x => x.Content)
            .NotNull()
            .WithMessage("Image is required.");

        RuleFor(x => x.FileName)
            .NotEmpty()
            .WithMessage("Image file name is required.");
    }


    public class VehicleFilterDtoValidator
        : AbstractValidator<VehicleFilterDto>
    {
        public VehicleFilterDtoValidator()
        {
            RuleFor(x => x.PageNumber)
                .GreaterThanOrEqualTo(1)
                .WithMessage("Page number must be at least 1.");

            RuleFor(x => x.PageSize)
                .InclusiveBetween(1, 100)
                .WithMessage("Page size must be between 1 and 100.");

            RuleFor(x => x.Type)
                .Must(type => !type.HasValue ||
                              Enum.IsDefined(type.Value))
                .WithMessage("Invalid vehicle type.");

            RuleFor(x => x.SortBy)
                .Must(value =>
                    string.IsNullOrWhiteSpace(value) ||
                    new[] { "platenumber", "model", "year", "type" }
                        .Contains(value.Trim().ToLowerInvariant()))
                .WithMessage("Invalid sort field.");

            RuleFor(x => x.SortDirection)
                .Must(value =>
                    string.IsNullOrWhiteSpace(value) ||
                    new[] { "asc", "desc" }
                        .Contains(value.Trim().ToLowerInvariant()))
                .WithMessage("Sort direction must be asc or desc.");
        }
    }


}
