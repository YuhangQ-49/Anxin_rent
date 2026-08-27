namespace AnXinRent.Infrastructure.Data;

public sealed class AppDataPaths
{
    public AppDataPaths(string? baseDirectory = null)
    {
        BaseDirectory = baseDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AnXinRent");
    }

    public string BaseDirectory { get; }
    public string DatabasePath => Path.Combine(BaseDirectory, "anxin-rent.db");
    public string AttachmentsDirectory => Path.Combine(BaseDirectory, "attachments");
    public string BackupsDirectory => Path.Combine(BaseDirectory, "backups");

    public void EnsureDirectories()
    {
        Directory.CreateDirectory(BaseDirectory);
        Directory.CreateDirectory(AttachmentsDirectory);
        Directory.CreateDirectory(BackupsDirectory);
    }
}
