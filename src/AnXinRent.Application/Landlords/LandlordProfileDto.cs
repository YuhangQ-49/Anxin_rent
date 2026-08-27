namespace AnXinRent.Application.Landlords;

public sealed record LandlordProfileDto(
    Guid Id,
    string Name,
    string? Phone,
    string? ReceiptTitle,
    bool IsDefault,
    bool IsActive,
    DateTimeOffset UpdatedAtUtc);

public sealed record SaveLandlordProfileRequest(
    Guid? Id,
    string Name,
    string? Phone,
    string? ReceiptTitle,
    bool MakeDefault);
