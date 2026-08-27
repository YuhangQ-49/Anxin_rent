using AnXinRent.Domain;
using AnXinRent.Domain.Renting;

namespace AnXinRent.Tests;

public sealed class ProratedRentCalculatorTests
{
    [Fact]
    public void CalculateCalendarMonth_CountsBothStartAndEndDays()
    {
        var result = ProratedRentCalculator.CalculateCalendarMonth(
            Money.FromYuan(2_000m), new DateOnly(2026, 9, 15), new DateOnly(2026, 9, 30));
        Assert.Equal(Money.FromYuan(1_066.67m), result);
    }

    [Fact]
    public void CalculateCalendarMonth_UsesLeapYearDayCount()
    {
        var result = ProratedRentCalculator.CalculateCalendarMonth(
            Money.FromYuan(2_000m), new DateOnly(2028, 2, 10), new DateOnly(2028, 2, 29));
        Assert.Equal(Money.FromYuan(1_379.31m), result);
    }

    [Fact]
    public void CalculateCalendarMonth_RejectsCrossMonthInput()
    {
        Assert.Throws<ArgumentException>(() => ProratedRentCalculator.CalculateCalendarMonth(
            Money.FromYuan(2_000m), new DateOnly(2026, 9, 30), new DateOnly(2026, 10, 1)));
    }
}
