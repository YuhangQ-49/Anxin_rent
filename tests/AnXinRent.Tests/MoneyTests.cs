using AnXinRent.Domain;

namespace AnXinRent.Tests;

public sealed class MoneyTests
{
    [Theory]
    [InlineData("12.345", 1235)]
    [InlineData("12.344", 1234)]
    [InlineData("0", 0)]
    public void FromYuan_RoundsHalfAwayFromZero(string yuanText, long expectedCents)
    {
        var money = Money.FromYuan(decimal.Parse(yuanText));
        Assert.Equal(expectedCents, money.Cents);
    }

    [Fact]
    public void RoundToWholeYuan_KeepsFinancialRoundingExplicit()
    {
        var money = new Money(106_667);
        Assert.Equal(new Money(106_700), money.RoundToWholeYuan());
    }
}
