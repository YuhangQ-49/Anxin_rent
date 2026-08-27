using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AnXinRent.Infrastructure.Data;

internal static class LocalDatabaseInitializer
{
    public static async Task InitializeAsync(
        DbContextOptions<AnXinRentDbContext> options,
        CancellationToken cancellationToken = default)
    {
        await using var context = new AnXinRentDbContext(options);
        await context.Database.EnsureCreatedAsync(cancellationToken);
        var connection = (SqliteConnection)context.Database.GetDbConnection();
        await connection.OpenAsync(cancellationToken);
        await EnsureColumnAsync(connection, "landlord_profiles", "ReceiptTitle", "TEXT NULL", cancellationToken);
        await EnsureColumnAsync(connection, "rental_units", "deposit_cents", "INTEGER NOT NULL DEFAULT 0", cancellationToken);
        await ExecuteAsync(connection, """
            CREATE TABLE IF NOT EXISTS tenants (
                Id TEXT NOT NULL CONSTRAINT PK_tenants PRIMARY KEY,
                Name TEXT NOT NULL, Phone TEXT NULL, IdDocumentType TEXT NULL, IdNumber TEXT NULL,
                EmergencyContact TEXT NULL, Cohabitants TEXT NULL, OccupantCount INTEGER NOT NULL,
                WeChatNote TEXT NULL, Vehicles TEXT NULL, Pets TEXT NULL, Notes TEXT NULL,
                IsArchived INTEGER NOT NULL, CreatedAtUtc TEXT NOT NULL, UpdatedAtUtc TEXT NOT NULL
            );
            """, cancellationToken);
        await ExecuteAsync(connection, """
            CREATE TABLE IF NOT EXISTS contracts (
                Id TEXT NOT NULL CONSTRAINT PK_contracts PRIMARY KEY,
                ContractNumber TEXT NOT NULL, RentalUnitId TEXT NOT NULL, TenantId TEXT NOT NULL,
                StartDate TEXT NOT NULL, EndDate TEXT NOT NULL, MoveInDate TEXT NOT NULL,
                monthly_rent_cents INTEGER NOT NULL, deposit_cents INTEGER NOT NULL,
                PaymentIntervalMonths INTEGER NOT NULL, FirstDueDate TEXT NOT NULL, GraceDays INTEGER NOT NULL,
                ActivationDate TEXT NOT NULL, Status TEXT NOT NULL, Notes TEXT NULL, PreviousContractId TEXT NULL,
                CreatedAtUtc TEXT NOT NULL, UpdatedAtUtc TEXT NOT NULL,
                CONSTRAINT FK_contracts_rental_units_RentalUnitId FOREIGN KEY (RentalUnitId) REFERENCES rental_units (Id) ON DELETE RESTRICT,
                CONSTRAINT FK_contracts_tenants_TenantId FOREIGN KEY (TenantId) REFERENCES tenants (Id) ON DELETE RESTRICT
            );
            """, cancellationToken);
        await ExecuteAsync(connection, "CREATE UNIQUE INDEX IF NOT EXISTS IX_contracts_ContractNumber ON contracts (ContractNumber);", cancellationToken);

        await using var versionCommand = connection.CreateCommand();
        versionCommand.CommandText = "PRAGMA user_version = 2;";
        await versionCommand.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand(); command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task EnsureColumnAsync(
        SqliteConnection connection,
        string table,
        string column,
        string definition,
        CancellationToken cancellationToken)
    {
        await using var inspect = connection.CreateCommand();
        inspect.CommandText = $"PRAGMA table_info({table});";
        await using var reader = await inspect.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }

        await reader.DisposeAsync();
        await using var alter = connection.CreateCommand();
        alter.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} {definition};";
        await alter.ExecuteNonQueryAsync(cancellationToken);
    }
}
