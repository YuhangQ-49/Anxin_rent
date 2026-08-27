namespace AnXinRent.Application.Properties;

public interface IPropertyService
{
    Task<IReadOnlyList<PropertyDto>> ListAsync(
        bool includeArchived = false,
        CancellationToken cancellationToken = default);

    Task<PropertyDto> SaveAsync(
        SavePropertyRequest request,
        CancellationToken cancellationToken = default);

    Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default);
}
