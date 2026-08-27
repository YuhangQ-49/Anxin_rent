namespace AnXinRent.Application.Tenants;

public interface ITenantService
{
    Task<IReadOnlyList<TenantDto>> ListAsync(bool includeArchived = false, CancellationToken cancellationToken = default);
    Task<TenantDto> SaveAsync(SaveTenantRequest request, CancellationToken cancellationToken = default);
    Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default);
}
