using Microsoft.EntityFrameworkCore;

namespace AnXinRent.Infrastructure.Data;

public sealed class AnXinRentDbContext(DbContextOptions<AnXinRentDbContext> options) : DbContext(options)
{
    public DbSet<LandlordProfileRecord> LandlordProfiles => Set<LandlordProfileRecord>();
    public DbSet<PropertyRecord> Properties => Set<PropertyRecord>();
    public DbSet<RentalUnitRecord> RentalUnits => Set<RentalUnitRecord>();
    public DbSet<TenantRecord> Tenants => Set<TenantRecord>();
    public DbSet<ContractRecord> Contracts => Set<ContractRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LandlordProfileRecord>(entity =>
        {
            entity.ToTable("landlord_profiles");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(30);
            entity.Property(x => x.ReceiptTitle).HasMaxLength(120);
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
            entity.Property(x => x.DepositCents).HasColumnName("deposit_cents");
            entity.HasIndex(x => new { x.PropertyId, x.Name }).IsUnique();
            entity.HasOne<PropertyRecord>()
                .WithMany()
                .HasForeignKey(x => x.PropertyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TenantRecord>(entity =>
        {
            entity.ToTable("tenants"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(30);
            entity.Property(x => x.IdNumber).HasMaxLength(80);
        });

        modelBuilder.Entity<ContractRecord>(entity =>
        {
            entity.ToTable("contracts"); entity.HasKey(x => x.Id);
            entity.Property(x => x.ContractNumber).HasMaxLength(50).IsRequired();
            entity.HasIndex(x => x.ContractNumber).IsUnique();
            entity.Property(x => x.MonthlyRentCents).HasColumnName("monthly_rent_cents");
            entity.Property(x => x.DepositCents).HasColumnName("deposit_cents");
            entity.HasOne<RentalUnitRecord>().WithMany().HasForeignKey(x => x.RentalUnitId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TenantRecord>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

public sealed class LandlordProfileRecord
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public string? Phone { get; set; }
    public string? ReceiptTitle { get; set; }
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
    public long DepositCents { get; set; }
    public bool IsWholeProperty { get; set; }
    public bool IsArchived { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
}

public sealed class TenantRecord
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public string? Phone { get; set; }
    public string? IdDocumentType { get; set; }
    public string? IdNumber { get; set; }
    public string? EmergencyContact { get; set; }
    public string? Cohabitants { get; set; }
    public int OccupantCount { get; set; } = 1;
    public string? WeChatNote { get; set; }
    public string? Vehicles { get; set; }
    public string? Pets { get; set; }
    public string? Notes { get; set; }
    public bool IsArchived { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
}

public sealed class ContractRecord
{
    public Guid Id { get; set; }
    public required string ContractNumber { get; set; }
    public Guid RentalUnitId { get; set; }
    public Guid TenantId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public DateOnly MoveInDate { get; set; }
    public long MonthlyRentCents { get; set; }
    public long DepositCents { get; set; }
    public int PaymentIntervalMonths { get; set; } = 1;
    public DateOnly FirstDueDate { get; set; }
    public int GraceDays { get; set; }
    public DateOnly ActivationDate { get; set; }
    public string Status { get; set; } = "Active";
    public string? Notes { get; set; }
    public Guid? PreviousContractId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
}
