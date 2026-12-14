using SafeDrive.Core.DTOs.Reports;
using SafeDrive.Core.Validators;

namespace SafeDrive.Tests.Reports;

public class DriverScorecardFilterDtoValidatorTests
{
    [Fact]
    public void ValidRange_IsValid()
    {
        var validator = new DriverScorecardFilterDtoValidator();

        var result = validator.Validate(new DriverScorecardFilterDto(
            new DateTime(2026, 12, 1),
            new DateTime(2026, 12, 10)));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void MissingDates_AreInvalid()
    {
        var validator = new DriverScorecardFilterDtoValidator();

        var result = validator.Validate(new DriverScorecardFilterDto(default, default));

        Assert.False(result.IsValid);
        Assert.True(result.Errors.Count >= 2);
    }

    [Fact]
    public void ReversedRange_IsInvalid()
    {
        var validator = new DriverScorecardFilterDtoValidator();

        var result = validator.Validate(new DriverScorecardFilterDto(
            new DateTime(2026, 12, 10),
            new DateTime(2026, 12, 1)));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void RangeOver366Days_IsInvalid()
    {
        var validator = new DriverScorecardFilterDtoValidator();

        var result = validator.Validate(new DriverScorecardFilterDto(
            new DateTime(2025, 1, 1),
            new DateTime(2026, 1, 3)));

        Assert.False(result.IsValid);
    }
}
