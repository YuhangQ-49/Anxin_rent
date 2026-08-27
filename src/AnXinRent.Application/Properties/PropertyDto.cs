namespace AnXinRent.Application.Properties;

public sealed record RentalUnitDto(
    Guid Id,
    string Name,
    long MonthlyRentCents,
    long DepositCents,
    bool IsWholeProperty);

public sealed record PropertyDto(
    Guid Id,
    Guid LandlordProfileId,
    string LandlordName,
    string Name,
    string Address,
    bool IsSharedRental,
    bool IsArchived,
    IReadOnlyList<RentalUnitDto> Units,
    DateTimeOffset UpdatedAtUtc)
{
    public string RentalModeText => IsSharedRental ? "合租" : "整租";
    public string UnitSummary => IsSharedRental ? string.Join("、", Units.Select(unit => unit.Name)) : "整套";
    public string MonthlyRentText => Units.Count == 0 ? "—" : $"¥{Units[0].MonthlyRentCents / 100m:N2}";
}

public sealed record SavePropertyRequest(
    Guid? Id,
    Guid LandlordProfileId,
    string Name,
    string Address,
    bool IsSharedRental,
    IReadOnlyList<string> RoomNames,
    long MonthlyRentCents,
    long DepositCents);
