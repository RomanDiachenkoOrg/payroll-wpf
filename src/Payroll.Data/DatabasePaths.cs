namespace Payroll.Data;

public static class DatabasePaths
{
    public const string AppFolderName = "AcmePayroll";
    public const string DatabaseFileName = "payroll.db";

    /// <summary>
    /// %LOCALAPPDATA%\AcmePayroll\payroll.db (created on demand).
    /// </summary>
    public static string GetDefaultDatabasePath()
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrEmpty(root))
        {
            root = AppContext.BaseDirectory;
        }

        var folder = Path.Combine(root, AppFolderName);
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, DatabaseFileName);
    }

    public static string BuildConnectionString(string databasePath) => $"Data Source={databasePath};Cache=Shared";
}
