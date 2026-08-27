using AnXinRent.Application.Landlords;
using AnXinRent.Application.Properties;
using AnXinRent.Infrastructure.Data;
using AnXinRent.Infrastructure.Landlords;
using AnXinRent.Infrastructure.Properties;

namespace AnXinRent.Tests;

public sealed class PropertyServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "AnXinRent.Tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task SaveWholeProperty_PersistsOneWholeUnitAcrossRestart()
    {
        var (landlords, properties) = await CreateServicesAsync();
        var owner = await landlords.SaveAsync(new SaveLandlordProfileRequest(null, "王女士", null, null, true));
        var saved = await properties.SaveAsync(new SavePropertyRequest(
            null, owner.Id, "阳光花园 2 栋 301", "建设路 88 号", false, [], 350_000, 350_000));

        var (_, restartedProperties) = await CreateServicesAsync();
        var loaded = Assert.Single(await restartedProperties.ListAsync());

        Assert.Equal(saved.Id, loaded.Id);
        Assert.False(loaded.IsSharedRental);
        var unit = Assert.Single(loaded.Units);
        Assert.True(unit.IsWholeProperty);
        Assert.Equal("整套", unit.Name);
        Assert.Equal(350_000, unit.MonthlyRentCents);
        Assert.Equal(350_000, unit.DepositCents);
    }

    [Fact]
    public async Task SaveSharedProperty_CreatesNamedRoomsWithoutDuplicates()
    {
        var (landlords, properties) = await CreateServicesAsync();
        var owner = await landlords.SaveAsync(new SaveLandlordProfileRequest(null, "本人", null, null, true));

        var saved = await properties.SaveAsync(new SavePropertyRequest(
            null, owner.Id, "合租房", "幸福路 6 号", true, ["主卧", "次卧", "主卧"], 180_000, 180_000));

        Assert.Equal(2, saved.Units.Count);
        Assert.Contains(saved.Units, unit => unit.Name == "主卧");
        Assert.Contains(saved.Units, unit => unit.Name == "次卧");
    }

    [Fact]
    public async Task Archive_HidesPropertyButKeepsHistory()
    {
        var (landlords, properties) = await CreateServicesAsync();
        var owner = await landlords.SaveAsync(new SaveLandlordProfileRequest(null, "本人", null, null, true));
        var saved = await properties.SaveAsync(new SavePropertyRequest(
            null, owner.Id, "旧房", "旧址", false, [], 100_000, 0));

        await properties.ArchiveAsync(saved.Id);

        Assert.Empty(await properties.ListAsync());
        Assert.True(Assert.Single(await properties.ListAsync(includeArchived: true)).IsArchived);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    private async Task<(ILandlordProfileService Landlords, IPropertyService Properties)> CreateServicesAsync()
    {
        var paths = new AppDataPaths(_directory);
        var landlordStore = new SqliteLandlordProfileService(paths);
        await landlordStore.InitializeAsync();
        return (landlordStore.ProfileService, new SqlitePropertyService(paths));
    }
}
