namespace AnXinRent.Domain.Renting;

public sealed record RentPeriod(
    int Sequence,
    DateOnly Start,
    DateOnly End,
    DateOnly DueDate,
    Money SuggestedRent,
    bool RequiresLandlordConfirmation);

public static class RentScheduleGenerator
{
    public static IReadOnlyList<RentPeriod> GenerateMonthly(
        DateOnly leaseStart,
        DateOnly leaseEnd,
        Money monthlyRent,
        int dueDay)
    {
        if (leaseEnd < leaseStart)
        {
            throw new ArgumentException("合同结束日期不能早于开始日期。", nameof(leaseEnd));
        }

        if (monthlyRent.Cents < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(monthlyRent), "月租金不能小于零。");
        }

        if (dueDay is < 1 or > 31)
        {
            throw new ArgumentOutOfRangeException(nameof(dueDay), "交租日必须在 1 到 31 之间。");
        }

        var periods = new List<RentPeriod>();
        for (var sequence = 1; ; sequence++)
        {
            var start = leaseStart.AddMonths(sequence - 1);
            if (start > leaseEnd)
            {
                break;
            }

            var plannedEnd = leaseStart.AddMonths(sequence).AddDays(-1);
            var end = plannedEnd < leaseEnd ? plannedEnd : leaseEnd;
            var isPartial = end < plannedEnd;

            periods.Add(new RentPeriod(
                sequence,
                start,
                end,
                ClampedDate(start.Year, start.Month, dueDay),
                monthlyRent,
                isPartial));
        }

        return periods;
    }

    private static DateOnly ClampedDate(int year, int month, int day)
    {
        var actualDay = Math.Min(day, DateTime.DaysInMonth(year, month));
        return new DateOnly(year, month, actualDay);
    }
}
