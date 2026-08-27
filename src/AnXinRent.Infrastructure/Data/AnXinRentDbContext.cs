using Microsoft.EntityFrameworkCore;

namespace AnXinRent.Infrastructure.Data;

public sealed class AnXinRentDbContext(DbContextOptions<AnXinRentDbContext> options) : DbContext(options)
{
    public DbSet<LandlordProfileRecord> LandlordProfiles => Set<LandlordProfileRecord>();
    public DbSet<PropertyRecord> Properties => Set<PropertyRecord>();
    public DbSet<RentalUnitRecord> RentalUnits => Set<RentalUnitRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LandlordProfileRecord>(entity =>
        {
            entity.ToTable("landlord_profiles");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(30);
        });

        modelBuilder.Entity<PropertyRecord>(entity =>
        {
            entity.ToTable("properties");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Address).HasMaxLength(300).IsRequired();
            entity.HasOne<LandlordProfileRecord>()
                .WithMany()
                .HasForeignKey(x => x.LandlordProfileId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RentalUnitRecord>(entity =>
        {
            entity.ToTable("rental_units");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(80).IsRequired();
            entity.Property(x => x.MonthlyRentCents).HasColumnName("monthly_rent_cents");
            entity.HasIndex(x => new { x.PropertyId, x.Name }).IsUnique();
            entity.HasOne<PropertyRecord>()
                .WithMany()
                .HasForeignKey(x => x.PropertyId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}

public sealed class LandlordProfileRecord
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public string? Phone { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
}

public sealed class PropertyRecord
{
    public Guid Id { get; set; }
    public Guid LandlordProfileId { get; set; }
    public required string Name { get; set; }
    public required string Address { get; set; }
    public bool IsSharedRental { get; set; }
    public bool IsArchived { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
}

public sealed class RentalUnitRecord
{
    public Guid Id { get; set; }
    public Guid PropertyId { get; set; }
    public required string Name { get; set; }
    public long MonthlyRentCents { get; set; }
    public bool IsWholeProperty { get; set; }
    public bool IsArchived { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
}
