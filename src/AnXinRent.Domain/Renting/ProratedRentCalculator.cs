namespace AnXinRent.Domain.Renting;

public static class ProratedRentCalculator
{
    /// <summary>按自然月实际天数计算不足月租金，开始日和结束日都计入。</summary>
    public static Money CalculateCalendarMonth(Money monthlyRent, DateOnly periodStart, DateOnly periodEnd)
    {
        if (monthlyRent.Cents < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(monthlyRent), "月租金不能小于零。");
        }

        if (periodEnd < periodStart)
        {
            throw new ArgumentException("结束日期不能早于开始日期。", nameof(periodEnd));
        }

        if (periodStart.Year != periodEnd.Year || periodStart.Month != periodEnd.Month)
        {
            throw new ArgumentException("不足月计算必须位于同一个自然月内。", nameof(periodEnd));
        }

        var daysInMonth = DateTime.DaysInMonth(periodStart.Year, periodStart.Month);
        var occupiedDays = periodEnd.DayNumber - periodStart.DayNumber + 1;
        var suggestedCents = decimal.Round(
            monthlyRent.Cents * occupiedDays / (decimal)daysInMonth,
            0,
            MidpointRounding.AwayFromZero);

        return new Money(checked((long)suggestedCents));
    }
}
