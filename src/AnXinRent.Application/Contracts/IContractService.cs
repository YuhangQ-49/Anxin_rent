namespace AnXinRent.Application.Contracts;

public interface IContractService
{
    Task<IReadOnlyList<ContractDto>> ListAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RentalUnitOptionDto>> ListUnitOptionsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TenantOptionDto>> ListTenantOptionsAsync(CancellationToken cancellationToken = default);
    Task<ContractDto> SaveAsync(SaveContractRequest request, CancellationToken cancellationToken = default);
    Task CancelAsync(Guid id, string reason, CancellationToken cancellationToken = default);
    Task<ContractDto> CreateRenewalAsync(Guid previousContractId, CancellationToken cancellationToken = default);
}
