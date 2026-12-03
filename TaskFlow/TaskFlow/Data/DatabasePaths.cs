using System;
using System.IO;

namespace TaskFlow.Data;

/// <summary>
/// Разделяет поставляемую с приложением демонстрационную БД и личную БД пользователя.
/// </summary>
public static class DatabasePaths
{
    public const string DatabaseFileName = "taskflow.db";
    public const string SeedDatabaseFileName = "taskflow.seed.db";

    public static string UserDataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "TaskFlow");

    public static string UserDatabasePath => Path.Combine(UserDataDirectory, DatabaseFileName);

    // Файл копируется из каталога проекта в выходной каталог приложения при сборке.
    public static string SeedDatabasePath => Path.Combine(
        AppContext.BaseDirectory, "Database", SeedDatabaseFileName);
}
