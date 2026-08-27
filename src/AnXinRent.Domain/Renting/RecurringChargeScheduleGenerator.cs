namespace AnXinRent.Domain.Renting;

public static class RecurringChargeScheduleGenerator
{
    public static IReadOnlyList<RentPeriod> Generate(
        DateOnly leaseStart, DateOnly leaseEnd, Money monthlyRent,
        int intervalMonths, DateOnly firstDueDate)
    {
        if (leaseEnd < leaseStart) throw new ArgumentException("合同结束日期不能早于开始日期。");
        if (monthlyRent.Cents < 0) throw new ArgumentOutOfRangeException(nameof(monthlyRent));
        if (intervalMonths is < 1 or > 24) throw new ArgumentOutOfRangeException(nameof(intervalMonths));
        var result = new List<RentPeriod>();
        for (var sequence = 1; ; sequence++)
        {
            var start = leaseStart.AddMonths((sequence - 1) * intervalMonths);
            if (start > leaseEnd) break;
            var plannedEnd = leaseStart.AddMonths(sequence * intervalMonths).AddDays(-1);
            var end = plannedEnd < leaseEnd ? plannedEnd : leaseEnd;
            var fullDays = plannedEnd.DayNumber - start.DayNumber + 1;
            var actualDays = end.DayNumber - start.DayNumber + 1;
            var fullAmount = checked(monthlyRent.Cents * intervalMonths);
            var cents = actualDays == fullDays
                ? fullAmount
                : (long)Math.Round(fullAmount * (decimal)actualDays / fullDays, MidpointRounding.AwayFromZero);
            result.Add(new RentPeriod(sequence, start, end, firstDueDate.AddMonths((sequence - 1) * intervalMonths), new Money(cents), actualDays != fullDays));
        }
        return result;
    }
}
