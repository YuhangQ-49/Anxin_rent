using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AnXinRent.Infrastructure.Data;

internal static class SqliteOptionsFactory
{
    public static DbContextOptions<AnXinRentDbContext> Create(AppDataPaths paths)
    {
        paths.EnsureDirectories();
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = paths.DatabasePath,
            Pooling = false,
            ForeignKeys = true,
        }.ToString();
        return new DbContextOptionsBuilder<AnXinRentDbContext>()
            .UseSqlite(connectionString)
            .Options;
    }
}
