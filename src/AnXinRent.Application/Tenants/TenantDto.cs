namespace AnXinRent.Application.Tenants;

public sealed record TenantDto(
    Guid Id, string Name, string? Phone, string? IdDocumentType, string? MaskedIdNumber,
    string? EmergencyContact, string? Cohabitants, int OccupantCount, string? WeChatNote,
    string? Vehicles, string? Pets, string? Notes, bool IsArchived, DateTimeOffset UpdatedAtUtc);

public sealed record SaveTenantRequest(
    Guid? Id, string Name, string? Phone, string? IdDocumentType, string? IdNumber,
    string? EmergencyContact, string? Cohabitants, int OccupantCount, string? WeChatNote,
    string? Vehicles, string? Pets, string? Notes);
