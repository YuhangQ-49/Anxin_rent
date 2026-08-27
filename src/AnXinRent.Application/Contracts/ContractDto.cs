namespace AnXinRent.Application.Contracts;

public sealed record RentalUnitOptionDto(Guid Id, string DisplayName, long DefaultRentCents, long DefaultDepositCents);
public sealed record TenantOptionDto(Guid Id, string DisplayName);

public sealed record ContractDto(
    Guid Id, string ContractNumber, Guid RentalUnitId, string UnitName, Guid TenantId, string TenantName,
    DateOnly StartDate, DateOnly EndDate, DateOnly MoveInDate, long MonthlyRentCents, long DepositCents,
    int PaymentIntervalMonths, DateOnly FirstDueDate, int GraceDays, DateOnly ActivationDate,
    string Status, string? Notes, Guid? PreviousContractId, DateTimeOffset UpdatedAtUtc)
{
    public string DateRangeText => $"{StartDate:yyyy-MM-dd} 至 {EndDate:yyyy-MM-dd}";
    public string RentText => $"¥{MonthlyRentCents / 100m:N2}";
    public string StatusText => Status switch { "Draft" => "草稿", "Pending" => "待入住", "Active" => "生效中", "Renewed" => "已续租", "MovedOut" => "已退租", "Cancelled" => "已作废", _ => Status };
}

public sealed record SaveContractRequest(
    Guid? Id, string? ContractNumber, Guid RentalUnitId, Guid TenantId,
    DateOnly StartDate, DateOnly EndDate, DateOnly MoveInDate,
    long MonthlyRentCents, long DepositCents, int PaymentIntervalMonths,
    DateOnly FirstDueDate, int GraceDays, DateOnly ActivationDate,
    bool SaveAsDraft, string? Notes, Guid? PreviousContractId = null);
