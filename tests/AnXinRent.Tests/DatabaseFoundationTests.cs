using AnXinRent.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AnXinRent.Tests;

public sealed class DatabaseFoundationTests
{
    [Fact]
    public void SqliteFoundation_PersistsLandlordPropertyAndRentalUnit()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<AnXinRentDbContext>()
            .UseSqlite(connection)
            .Options;

        using var context = new AnXinRentDbContext(options);
        context.Database.EnsureCreated();

        var now = DateTimeOffset.UtcNow;
        var landlordId = Guid.NewGuid();
        var propertyId = Guid.NewGuid();
        context.LandlordProfiles.Add(new LandlordProfileRecord
        {
            Id = landlordId,
            Name = "示例房东",
            IsDefault = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        });
        context.Properties.Add(new PropertyRecord
        {
            Id = propertyId,
            LandlordProfileId = landlordId,
            Name = "示例小区 1 栋 101",
            Address = "仅用于自动化测试的虚构地址",
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        });
        context.RentalUnits.Add(new RentalUnitRecord
        {
            Id = Guid.NewGuid(),
            PropertyId = propertyId,
            Name = "整套",
            IsWholeProperty = true,
            MonthlyRentCents = 200_000,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        });

        context.SaveChanges();

        var savedUnit = context.RentalUnits.Single();
        Assert.Equal(200_000, savedUnit.MonthlyRentCents);
        Assert.Equal("示例小区 1 栋 101", context.Properties.Single().Name);
        Assert.Equal("示例房东", context.LandlordProfiles.Single().Name);
    }
}
