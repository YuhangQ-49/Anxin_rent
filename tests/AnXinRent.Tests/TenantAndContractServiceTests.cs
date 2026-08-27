using AnXinRent.Application.Contracts;
using AnXinRent.Application.Landlords;
using AnXinRent.Application.Properties;
using AnXinRent.Application.Tenants;
using AnXinRent.Infrastructure.Contracts;
using AnXinRent.Infrastructure.Data;
using AnXinRent.Infrastructure.Landlords;
using AnXinRent.Infrastructure.Properties;
using AnXinRent.Infrastructure.Tenants;

namespace AnXinRent.Tests;

public sealed class TenantAndContractServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "AnXinRent.Tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task Tenant_PersistsAndMasksIdentityNumber()
    {
        var (_, _, tenants, _) = await CreateAsync();
        var saved = await tenants.SaveAsync(new SaveTenantRequest(null, "李先生", "13900000000", "身份证", "110101199001011234", null, null, 1, null, null, null, null));
        var (_, _, restarted, _) = await CreateAsync();
        var loaded = Assert.Single(await restarted.ListAsync());
        Assert.Equal(saved.Id, loaded.Id); Assert.Equal("11**************34", loaded.MaskedIdNumber);
    }

    [Fact]
    public async Task Contract_RejectsOverlappingActiveDatesButAllowsDraft()
    {
        var (landlords, properties, tenants, contracts) = await CreateAsync();
        var owner = await landlords.SaveAsync(new SaveLandlordProfileRequest(null, "本人", null, null, true));
        var property = await properties.SaveAsync(new SavePropertyRequest(null, owner.Id, "一号房", "测试路 1 号", false, [], 200000, 200000));
        var firstTenant = await tenants.SaveAsync(Tenant("甲租客")); var secondTenant = await tenants.SaveAsync(Tenant("乙租客"));
        var unit = Assert.Single(property.Units);
        await contracts.SaveAsync(Contract(unit.Id, firstTenant.Id, new(2026, 1, 1), new(2026, 12, 31), false));

        await Assert.ThrowsAsync<InvalidOperationException>(() => contracts.SaveAsync(Contract(unit.Id, secondTenant.Id, new(2026, 6, 1), new(2027, 5, 31), false)));
        var draft = await contracts.SaveAsync(Contract(unit.Id, secondTenant.Id, new(2026, 6, 1), new(2027, 5, 31), true));
        Assert.Equal("Draft", draft.Status);
    }

    [Fact]
    public async Task TenantWithActiveContract_CannotBeArchived()
    {
        var (landlords, properties, tenants, contracts) = await CreateAsync();
        var owner = await landlords.SaveAsync(new SaveLandlordProfileRequest(null, "本人", null, null, true));
        var property = await properties.SaveAsync(new SavePropertyRequest(null, owner.Id, "一号房", "测试路", false, [], 100000, 0));
        var tenant = await tenants.SaveAsync(Tenant("甲租客"));
        await contracts.SaveAsync(Contract(property.Units[0].Id, tenant.Id, DateOnly.FromDateTime(DateTime.Today), DateOnly.FromDateTime(DateTime.Today.AddYears(1)), false));
        await Assert.ThrowsAsync<InvalidOperationException>(() => tenants.ArchiveAsync(tenant.Id));
    }

    [Fact]
    public async Task PropertyWithContract_CannotChangeRentalStructure()
    {
        var (landlords, properties, tenants, contracts) = await CreateAsync();
        var owner = await landlords.SaveAsync(new SaveLandlordProfileRequest(null, "本人", null, null, true));
        var property = await properties.SaveAsync(new SavePropertyRequest(null, owner.Id, "一号房", "测试路", false, [], 100000, 0));
        var tenant = await tenants.SaveAsync(Tenant("甲租客"));
        await contracts.SaveAsync(Contract(property.Units[0].Id, tenant.Id, new(2026, 1, 1), new(2026, 12, 31), false));

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => properties.SaveAsync(
            new(property.Id, owner.Id, property.Name, property.Address, true, ["主卧"], 100000, 0)));

        Assert.Contains("已有合同", error.Message);
        Assert.Single((await properties.ListAsync()).Single().Units);
    }

    private static SaveTenantRequest Tenant(string name) => new(null, name, null, null, null, null, null, 1, null, null, null, null);
    private static SaveContractRequest Contract(Guid unitId, Guid tenantId, DateOnly start, DateOnly end, bool draft) => new(null, null, unitId, tenantId, start, end, start, 200000, 200000, 1, start, 0, start, draft, null);
    private async Task<(AnXinRent.Application.Landlords.ILandlordProfileService, IPropertyService, ITenantService, IContractService)> CreateAsync()
    {
        var paths = new AppDataPaths(_directory); var landlordStore = new SqliteLandlordProfileService(paths); await landlordStore.InitializeAsync();
        return (landlordStore.ProfileService, new SqlitePropertyService(paths), new SqliteTenantService(paths), new SqliteContractService(paths));
    }
    public void Dispose() { if (Directory.Exists(_directory)) Directory.Delete(_directory, true); }
}
