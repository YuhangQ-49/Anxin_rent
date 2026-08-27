namespace AnXinRent.Application.Landlords;

public interface ILandlordProfileService
{
    Task<IReadOnlyList<LandlordProfileDto>> ListAsync(
        bool includeInactive = true,
        CancellationToken cancellationToken = default);

    Task<LandlordProfileDto> SaveAsync(
        SaveLandlordProfileRequest request,
        CancellationToken cancellationToken = default);

    Task SetDefaultAsync(Guid id, CancellationToken cancellationToken = default);

    Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default);
}
