using AnXinRent.Domain;
using AnXinRent.Domain.Renting;

namespace AnXinRent.Tests;

public sealed class RecurringChargeScheduleGeneratorTests
{
    [Fact]
    public void Generate_Quarterly_CreatesFourFullPeriods()
    {
        var periods = RecurringChargeScheduleGenerator.Generate(new(2026,1,1),new(2026,12,31),Money.FromYuan(2000),3,new(2026,1,1));
        Assert.Equal(4, periods.Count); Assert.All(periods, x => Assert.Equal(600000, x.SuggestedRent.Cents));
    }
    [Fact]
    public void Generate_PartialFinalPeriod_IsProratedAndFlagged()
    {
        var periods = RecurringChargeScheduleGenerator.Generate(new(2026,1,1),new(2026,2,15),Money.FromYuan(3100),1,new(2026,1,1));
        Assert.Equal(2, periods.Count); Assert.True(periods[1].RequiresLandlordConfirmation); Assert.Equal(166071, periods[1].SuggestedRent.Cents);
    }
}
