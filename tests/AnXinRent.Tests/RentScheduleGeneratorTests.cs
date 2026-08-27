using AnXinRent.Domain;
using AnXinRent.Domain.Renting;

namespace AnXinRent.Tests;

public sealed class RentScheduleGeneratorTests
{
    [Fact]
    public void GenerateMonthly_UsesOriginalAnchorWithoutMonthEndDrift()
    {
        var periods = RentScheduleGenerator.GenerateMonthly(
            new DateOnly(2026, 1, 31), new DateOnly(2026, 4, 30), Money.FromYuan(2_000m), 31);

        Assert.Collection(
            periods,
            period => Assert.Equal((new DateOnly(2026, 1, 31), new DateOnly(2026, 2, 27)), (period.Start, period.End)),
            period => Assert.Equal((new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 30)), (period.Start, period.End)),
            period => Assert.Equal((new DateOnly(2026, 3, 31), new DateOnly(2026, 4, 29)), (period.Start, period.End)),
            period => Assert.Equal((new DateOnly(2026, 4, 30), new DateOnly(2026, 4, 30)), (period.Start, period.End)));
    }

    [Fact]
    public void GenerateMonthly_ClampsMissingDueDayToMonthEnd()
    {
        var periods = RentScheduleGenerator.GenerateMonthly(
            new DateOnly(2026, 2, 1), new DateOnly(2026, 3, 31), Money.FromYuan(2_000m), 31);

        Assert.Equal(new DateOnly(2026, 2, 28), periods[0].DueDate);
        Assert.Equal(new DateOnly(2026, 3, 31), periods[1].DueDate);
    }

    [Fact]
    public void GenerateMonthly_MarksShortFinalPeriodForConfirmation()
    {
        var periods = RentScheduleGenerator.GenerateMonthly(
            new DateOnly(2026, 1, 1), new DateOnly(2026, 2, 10), Money.FromYuan(2_000m), 1);

        Assert.False(periods[0].RequiresLandlordConfirmation);
        Assert.True(periods[1].RequiresLandlordConfirmation);
    }
}
