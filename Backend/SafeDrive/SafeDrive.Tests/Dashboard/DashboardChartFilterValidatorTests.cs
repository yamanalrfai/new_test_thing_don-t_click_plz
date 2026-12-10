using SafeDrive.Core.DTOs.Dashboard;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Validators;

namespace SafeDrive.Tests.Dashboard;

public class DashboardChartFilterValidatorTests
{
    [Fact]
    public void FleetScoreHistoryValidator_DefaultValues_AreValid()
    {
        var validator = new FleetScoreHistoryFilterDtoValidator();
        var result = validator.Validate(new FleetScoreHistoryFilterDto());

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(53)]
    public void FleetScoreHistoryValidator_OutOfRangeWeeks_IsInvalid(int weeks)
    {
        var validator = new FleetScoreHistoryFilterDtoValidator();
        var result = validator.Validate(new FleetScoreHistoryFilterDto(Weeks: weeks));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void FleetScoreHistoryValidator_FromDateAfterToDate_IsInvalid()
    {
        var validator = new FleetScoreHistoryFilterDtoValidator();
        var result = validator.Validate(new FleetScoreHistoryFilterDto(
            FromDate: new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc),
            ToDate: new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void EventsByTypeValidator_ValidFilter_Passes()
    {
        var validator = new EventsByTypeFilterDtoValidator();
        var result = validator.Validate(new EventsByTypeFilterDto(
            Days: 30,
            DriverId: 5,
            Severity: SeverityLevel.High));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(366)]
    public void EventsByTypeValidator_OutOfRangeDays_IsInvalid(int days)
    {
        var validator = new EventsByTypeFilterDtoValidator();
        var result = validator.Validate(new EventsByTypeFilterDto(Days: days));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void EventsByTypeValidator_InvalidDriverIdAndSeverity_IsInvalid()
    {
        var validator = new EventsByTypeFilterDtoValidator();
        var result = validator.Validate(new EventsByTypeFilterDto(
            DriverId: 0,
            Severity: (SeverityLevel)999));

        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count);
    }

    [Fact]
    public void DriverWeeklyHistoryValidator_ValidatesWeeksAndDateOrder()
    {
        var validator = new DriverWeeklyHistoryFilterDtoValidator();

        Assert.True(validator.Validate(new DriverWeeklyHistoryFilterDto()).IsValid);
        Assert.False(validator.Validate(new DriverWeeklyHistoryFilterDto(Weeks: 0)).IsValid);
        Assert.False(validator.Validate(new DriverWeeklyHistoryFilterDto(
            FromDate: new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc),
            ToDate: new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc))).IsValid);
    }
}
