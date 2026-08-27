using Microsoft.EntityFrameworkCore;

namespace AnXinRent.Infrastructure.Data;

public sealed class AnXinRentDbContext(DbContextOptions<AnXinRentDbContext> options) : DbContext(options)
{
    public DbSet<LandlordProfileRecord> LandlordProfiles => Set<LandlordProfileRecord>();
    public DbSet<PropertyRecord> Properties => Set<PropertyRecord>();
    public DbSet<RentalUnitRecord> RentalUnits => Set<RentalUnitRecord>();
    public DbSet<TenantRecord> Tenants => Set<TenantRecord>();
    public DbSet<ContractRecord> Contracts => Set<ContractRecord>();
    public DbSet<BillRecord> Bills => Set<BillRecord>();
    public DbSet<PaymentRecord> Payments => Set<PaymentRecord>();
    public DbSet<PaymentAllocationRecord> PaymentAllocations => Set<PaymentAllocationRecord>();
    public DbSet<DepositTransactionRecord> DepositTransactions => Set<DepositTransactionRecord>();
    public DbSet<TenantCreditTransactionRecord> TenantCreditTransactions => Set<TenantCreditTransactionRecord>();
    public DbSet<ReceiptSnapshotRecord> ReceiptSnapshots => Set<ReceiptSnapshotRecord>();
    public DbSet<ReceiptPrintLogRecord> ReceiptPrintLogs => Set<ReceiptPrintLogRecord>();
    public DbSet<UtilityReadingRecord> UtilityReadings => Set<UtilityReadingRecord>();
    public DbSet<RepairRecord> RepairRecords => Set<RepairRecord>();
    public DbSet<ReminderRecord> ReminderRecords => Set<ReminderRecord>();
    public DbSet<MoveOutSettlementRecord> MoveOutSettlements => Set<MoveOutSettlementRecord>();
    public DbSet<AttachmentRecord> Attachments => Set<AttachmentRecord>();
    public DbSet<AppSettingRecord> AppSettings => Set<AppSettingRecord>();
    public DbSet<AuditLogRecord> AuditLogs => Set<AuditLogRecord>();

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
        modelBuilder.Entity<BillRecord>(entity => { entity.ToTable("bills"); entity.HasKey(x=>x.Id); entity.HasIndex(x=>new{x.ContractId,x.Type,x.PeriodStart,x.PeriodEnd}).IsUnique(); entity.Property(x=>x.OriginalAmountCents).HasColumnName("original_amount_cents"); entity.Property(x=>x.DiscountCents).HasColumnName("discount_cents"); entity.HasOne<ContractRecord>().WithMany().HasForeignKey(x=>x.ContractId).OnDelete(DeleteBehavior.Restrict); });
        modelBuilder.Entity<PaymentRecord>(entity => { entity.ToTable("payments"); entity.HasKey(x=>x.Id); entity.HasIndex(x=>x.Number).IsUnique(); entity.HasIndex(x=>x.RequestId).IsUnique(); entity.Property(x=>x.AmountCents).HasColumnName("amount_cents"); entity.HasOne<TenantRecord>().WithMany().HasForeignKey(x=>x.TenantId).OnDelete(DeleteBehavior.Restrict); });
        modelBuilder.Entity<PaymentAllocationRecord>(entity => { entity.ToTable("payment_allocations"); entity.HasKey(x=>x.Id); entity.Property(x=>x.AmountCents).HasColumnName("amount_cents"); entity.HasOne<PaymentRecord>().WithMany().HasForeignKey(x=>x.PaymentId).OnDelete(DeleteBehavior.Restrict); entity.HasOne<BillRecord>().WithMany().HasForeignKey(x=>x.BillId).OnDelete(DeleteBehavior.Restrict); });
        modelBuilder.Entity<DepositTransactionRecord>(entity => { entity.ToTable("deposit_transactions"); entity.HasKey(x=>x.Id); entity.Property(x=>x.AmountCents).HasColumnName("amount_cents"); entity.HasOne<ContractRecord>().WithMany().HasForeignKey(x=>x.ContractId).OnDelete(DeleteBehavior.Restrict); });
        modelBuilder.Entity<TenantCreditTransactionRecord>(entity => { entity.ToTable("tenant_credit_transactions"); entity.HasKey(x=>x.Id); entity.Property(x=>x.AmountCents).HasColumnName("amount_cents"); entity.HasOne<TenantRecord>().WithMany().HasForeignKey(x=>x.TenantId).OnDelete(DeleteBehavior.Restrict); });
        modelBuilder.Entity<ReceiptSnapshotRecord>(entity=>{entity.ToTable("receipt_snapshots");entity.HasKey(x=>x.Id);entity.HasIndex(x=>x.PaymentId).IsUnique();entity.HasIndex(x=>new{x.LandlordProfileId,x.Sequence}).IsUnique();entity.Property(x=>x.AmountCents).HasColumnName("amount_cents");entity.HasOne<PaymentRecord>().WithMany().HasForeignKey(x=>x.PaymentId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<ReceiptPrintLogRecord>(entity=>{entity.ToTable("receipt_print_logs");entity.HasKey(x=>x.Id);entity.HasOne<ReceiptSnapshotRecord>().WithMany().HasForeignKey(x=>x.ReceiptSnapshotId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<UtilityReadingRecord>(e=>{e.ToTable("utility_readings");e.HasKey(x=>x.Id);e.HasOne<ContractRecord>().WithMany().HasForeignKey(x=>x.ContractId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<RepairRecord>(e=>{e.ToTable("repair_records");e.HasKey(x=>x.Id);e.HasOne<ContractRecord>().WithMany().HasForeignKey(x=>x.ContractId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<ReminderRecord>(e=>{e.ToTable("reminder_records");e.HasKey(x=>x.Id);e.HasOne<BillRecord>().WithMany().HasForeignKey(x=>x.BillId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<MoveOutSettlementRecord>(e=>{e.ToTable("move_out_settlements");e.HasKey(x=>x.Id);e.HasIndex(x=>x.ContractId).IsUnique();e.HasOne<ContractRecord>().WithMany().HasForeignKey(x=>x.ContractId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<AttachmentRecord>(e=>{e.ToTable("attachments");e.HasKey(x=>x.Id);e.Property(x=>x.OriginalFileName).HasMaxLength(260).IsRequired();e.Property(x=>x.StoredFileName).HasMaxLength(100).IsRequired();e.HasIndex(x=>x.StoredFileName).IsUnique();});
        modelBuilder.Entity<AppSettingRecord>(e=>{e.ToTable("app_settings");e.HasKey(x=>x.Key);e.Property(x=>x.Key).HasMaxLength(100);});
        modelBuilder.Entity<AuditLogRecord>(e=>{e.ToTable("audit_logs");e.HasKey(x=>x.Id);e.HasIndex(x=>new{x.EntityType,x.EntityId});});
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

public sealed class BillRecord { public Guid Id{get;set;} public required string Number{get;set;} public Guid ContractId{get;set;} public string Type{get;set;}="Rent"; public DateOnly PeriodStart{get;set;} public DateOnly PeriodEnd{get;set;} public DateOnly DueDate{get;set;} public long OriginalAmountCents{get;set;} public long DiscountCents{get;set;} public string Status{get;set;}="Pending"; public string Source{get;set;}="Contract"; public string? Notes{get;set;} public DateTimeOffset CreatedAtUtc{get;set;} public DateTimeOffset UpdatedAtUtc{get;set;} }
public sealed class PaymentRecord { public Guid Id{get;set;} public Guid?RequestId{get;set;} public required string Number{get;set;} public Guid TenantId{get;set;} public DateOnly ReceivedDate{get;set;} public long AmountCents{get;set;} public string Method{get;set;}="微信"; public string? Reference{get;set;} public string? Notes{get;set;} public string Status{get;set;}="Confirmed"; public DateTimeOffset CreatedAtUtc{get;set;} public DateTimeOffset UpdatedAtUtc{get;set;} }
public sealed class PaymentAllocationRecord { public Guid Id{get;set;} public Guid PaymentId{get;set;} public Guid BillId{get;set;} public long AmountCents{get;set;} public bool IsVoided{get;set;} public DateTimeOffset CreatedAtUtc{get;set;} }
public sealed class DepositTransactionRecord { public Guid Id{get;set;} public Guid ContractId{get;set;} public Guid? PaymentId{get;set;} public string Type{get;set;}="Received"; public long AmountCents{get;set;} public bool IsVoided{get;set;} public string? Notes{get;set;} public DateTimeOffset CreatedAtUtc{get;set;} }
public sealed class TenantCreditTransactionRecord { public Guid Id{get;set;} public Guid TenantId{get;set;} public Guid? PaymentId{get;set;} public string Type{get;set;}="Credit"; public long AmountCents{get;set;} public bool IsVoided{get;set;} public DateTimeOffset CreatedAtUtc{get;set;} }
public sealed class ReceiptSnapshotRecord { public Guid Id{get;set;} public Guid PaymentId{get;set;} public Guid LandlordProfileId{get;set;} public int Sequence{get;set;} public required string ReceiptNumber{get;set;} public required string LandlordName{get;set;} public required string ReceiptTitle{get;set;} public required string TenantName{get;set;} public required string UnitName{get;set;} public required string PaymentNumber{get;set;} public DateOnly ReceivedDate{get;set;} public long AmountCents{get;set;} public required string Method{get;set;} public required string ItemsText{get;set;} public DateTimeOffset CreatedAtUtc{get;set;} }
public sealed class ReceiptPrintLogRecord { public Guid Id{get;set;} public Guid ReceiptSnapshotId{get;set;} public DateTimeOffset PrintedAtUtc{get;set;} public required string PrinterName{get;set;} public int Copies{get;set;} public required string PaperSize{get;set;} }
public sealed class UtilityReadingRecord { public Guid Id{get;set;}public Guid ContractId{get;set;}public DateOnly ReadingDate{get;set;}public long PreviousWaterMilli{get;set;}public long CurrentWaterMilli{get;set;}public long WaterPriceCents{get;set;}public long PreviousElectricMilli{get;set;}public long CurrentElectricMilli{get;set;}public long ElectricPriceCents{get;set;}public long OtherCents{get;set;}public Guid?WaterBillId{get;set;}public Guid?ElectricBillId{get;set;}public Guid?OtherBillId{get;set;}public string?Notes{get;set;}public DateTimeOffset CreatedAtUtc{get;set;} }
public sealed class RepairRecord { public Guid Id{get;set;}public Guid ContractId{get;set;}public DateOnly ReportedDate{get;set;}public DateOnly?RepairedDate{get;set;}public required string Category{get;set;}public required string Description{get;set;}public string?Vendor{get;set;}public long TotalCents{get;set;}public long LandlordCents{get;set;}public long TenantCents{get;set;}public bool TenantPaidVendorDirectly{get;set;}public Guid?BillId{get;set;}public string?Notes{get;set;}public DateTimeOffset CreatedAtUtc{get;set;}public DateTimeOffset UpdatedAtUtc{get;set;} }
public sealed class ReminderRecord { public Guid Id{get;set;}public Guid BillId{get;set;}public DateTimeOffset SentAtUtc{get;set;}public required string Method{get;set;}public required string Content{get;set;}public string?Reply{get;set;}public DateOnly?PromiseDate{get;set;} }
public sealed class MoveOutSettlementRecord { public Guid Id{get;set;}public Guid ContractId{get;set;}public DateOnly ActualMoveOutDate{get;set;}public long OutstandingCents{get;set;}public long DamageCents{get;set;}public long DepositBalanceCents{get;set;}public long CreditBalanceCents{get;set;}public long RefundDueCents{get;set;}public long TenantOwesCents{get;set;}public bool RefundPaid{get;set;}public string?Notes{get;set;}public DateTimeOffset ConfirmedAtUtc{get;set;} }
public sealed class AttachmentRecord { public Guid Id{get;set;}public required string OwnerType{get;set;}public Guid OwnerId{get;set;}public required string OriginalFileName{get;set;}public required string StoredFileName{get;set;}public required string MimeType{get;set;}public long SizeBytes{get;set;}public bool IsArchived{get;set;}public DateTimeOffset CreatedAtUtc{get;set;} }
public sealed class AppSettingRecord { public required string Key{get;set;}public required string Value{get;set;}public DateTimeOffset UpdatedAtUtc{get;set;} }
public sealed class AuditLogRecord { public Guid Id{get;set;}public required string Action{get;set;}public required string EntityType{get;set;}public Guid EntityId{get;set;}public required string Details{get;set;}public DateTimeOffset CreatedAtUtc{get;set;} }
