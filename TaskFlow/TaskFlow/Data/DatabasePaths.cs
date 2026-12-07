using System;
using System.IO;

namespace TaskFlow.Data;

/// <summary>Путь к единой SQLite-базе TaskFlow, размещённой в папке проекта.</summary>
public static class DatabasePaths
{
    public const string DatabaseFileName = "taskflow.db";
    public const string SeedDatabaseFileName = "taskflow.seed.db";
    private static long? _activeUserId;
    private static string? _databasePath;

    public static string UserDataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TaskFlow");

    // Старые пути оставлены только для переноса данных из предыдущей версии приложения.
    public static string AccountsDatabasePath => Path.Combine(UserDataDirectory, "accounts.db");
    public static string UsersDirectory => Path.Combine(UserDataDirectory, "Users");
    public static string LegacySingleUserDatabasePath => Path.Combine(UserDataDirectory, "taskflow.db");
    public static string LegacyJsonPath => Path.Combine(UserDataDirectory, "taskflow.json");

    public static string DatabasePath => _databasePath ??= ResolveDatabasePath();
    public static string UserDatabasePath => DatabasePath;
    public static string SeedDatabasePath => Path.Combine(FindProjectDirectory() ?? AppContext.BaseDirectory,
        "Database", SeedDatabaseFileName);
    public static long ActiveUserId => _activeUserId ??
        throw new InvalidOperationException("Сначала необходимо выбрать пользователя.");

    public static void SelectUser(long userId)
    {
        if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId));
        _activeUserId = userId;
    }

    private static string ResolveDatabasePath()
    {
        var projectDirectory = FindProjectDirectory();
        var directory = projectDirectory is not null
            ? Path.Combine(projectDirectory, "Database")
            : Path.Combine(AppContext.BaseDirectory, "Database");
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, DatabaseFileName);
    }

    private static string? FindProjectDirectory()
    {
        DirectoryInfo? current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "TaskFlow.csproj")))
                return current.FullName;
            current = current.Parent;
        }
        return null;
    }
}
