using System;
using System.IO;

namespace TaskFlow.Data;

/// <summary>Пути к общей базе учётных записей и отдельным базам пользователей.</summary>
public static class DatabasePaths
{
    public const string SeedDatabaseFileName = "taskflow.seed.db";
    private static long? _activeUserId;

    public static string UserDataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TaskFlow");

    public static string AccountsDatabasePath => Path.Combine(UserDataDirectory, "accounts.db");
    public static string UsersDirectory => Path.Combine(UserDataDirectory, "Users");
    public static string LegacySingleUserDatabasePath => Path.Combine(UserDataDirectory, "taskflow.db");
    public static string LegacyJsonPath => Path.Combine(UserDataDirectory, "taskflow.json");

    public static string UserDatabasePath
    {
        get
        {
            if (_activeUserId is null)
                throw new InvalidOperationException("Сначала необходимо выбрать пользователя.");
            return Path.Combine(UsersDirectory, $"user_{_activeUserId.Value}.db");
        }
    }

    public static string SeedDatabasePath => Path.Combine(
        AppContext.BaseDirectory, "Database", SeedDatabaseFileName);

    public static void SelectUser(long userId)
    {
        if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId));
        Directory.CreateDirectory(UsersDirectory);
        _activeUserId = userId;
    }
}
