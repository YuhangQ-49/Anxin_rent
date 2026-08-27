namespace AnXinRent.Domain;

/// <summary>精确的人民币金额。持久化与计算均以“分”为单位。</summary>
public readonly record struct Money(long Cents) : IComparable<Money>
{
    public static Money Zero => new(0);

    public decimal Yuan => Cents / 100m;

    public static Money FromYuan(decimal yuan)
    {
        var cents = decimal.Round(yuan * 100m, 0, MidpointRounding.AwayFromZero);
        return new Money(checked((long)cents));
    }

    public Money RoundToWholeYuan() => FromYuan(decimal.Round(Yuan, 0, MidpointRounding.AwayFromZero));

    public int CompareTo(Money other) => Cents.CompareTo(other.Cents);

    public override string ToString() => $"¥{Yuan:N2}";

    public static Money operator +(Money left, Money right) => new(checked(left.Cents + right.Cents));

    public static Money operator -(Money left, Money right) => new(checked(left.Cents - right.Cents));
}
