using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Data;
using TaskFlow.Models;

namespace TaskFlow.Services;

public class AppData
{
    public List<TaskItem> Tasks { get; set; } = new();
    public List<CalendarEvent> Events { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public List<NotificationItem> Notifications { get; set; } = new();
    public AppSettings Settings { get; set; } = new();
}

public static class TaskStorageService
{
    // Старый JSON-файл поддерживается для переноса данных из ранних версий приложения.
    private static string LegacyJsonPath => Path.Combine(DatabasePaths.UserDataDirectory, "taskflow.json");

    /// <summary>
    /// Загружает личную БД пользователя. Если её ещё нет, сначала импортирует старый JSON,
    /// а при его отсутствии создаёт рабочую копию демонстрационной БД.
    /// </summary>
    public static AppData Load()
    {
        EnsureUserDatabase();

        using var db = new TaskFlowDbContext();
        db.Database.EnsureCreated();

        return ReadData(db);
    }

    private static void EnsureUserDatabase()
    {
        Directory.CreateDirectory(DatabasePaths.UserDataDirectory);

        if (File.Exists(DatabasePaths.UserDatabasePath))
            return; // Никогда не заменяем уже существующую пользовательскую БД.

        // Если пользователь обновился со старой JSON-версии, сохраняем его данные,
        // а не подменяем их демонстрационным набором.
        if (File.Exists(LegacyJsonPath))
        {
            ImportLegacyJson();
            return;
        }

        var seedPath = DatabasePaths.SeedDatabasePath;
        if (File.Exists(seedPath))
        {
            File.Copy(seedPath, DatabasePaths.UserDatabasePath, overwrite: false);
            return;
        }

        // Резервный сценарий для запуска без seed-файла (например, при локальной отладке).
        using var db = new TaskFlowDbContext();
        db.Database.EnsureCreated();
    }

    private static void ImportLegacyJson()
    {
        var json = File.ReadAllText(LegacyJsonPath);
        var oldData = JsonSerializer.Deserialize<AppData>(json);

        using var db = new TaskFlowDbContext();
        db.Database.EnsureCreated();

        if (oldData is null)
            return;

        db.Tasks.AddRange(oldData.Tasks);
        db.Events.AddRange(oldData.Events);
        db.Categories.AddRange(oldData.Categories);
        db.Notifications.AddRange(oldData.Notifications);
        oldData.Settings.Id = 1;
        db.Settings.Add(oldData.Settings);
        db.SaveChanges();

        // Исходный JSON не удаляем: он остаётся резервной копией до ручного удаления.
    }

    private static AppData ReadData(TaskFlowDbContext db) => new()
    {
        Tasks = db.Tasks.AsNoTracking().ToList(),
        Events = db.Events.AsNoTracking().ToList(),
        Categories = db.Categories.AsNoTracking().ToList(),
        Notifications = db.Notifications.AsNoTracking().ToList(),
        Settings = db.Settings.AsNoTracking().FirstOrDefault() ?? new AppSettings()
    };

    public static void Save(AppData data)
    {
        EnsureUserDatabase();

        using var db = new TaskFlowDbContext();
        db.Database.EnsureCreated();
        using var transaction = db.Database.BeginTransaction();

        db.Tasks.ExecuteDelete();
        db.Events.ExecuteDelete();
        db.Categories.ExecuteDelete();
        db.Notifications.ExecuteDelete();
        db.Settings.ExecuteDelete();

        db.Tasks.AddRange(data.Tasks);
        db.Events.AddRange(data.Events);
        db.Categories.AddRange(data.Categories);
        db.Notifications.AddRange(data.Notifications);
        data.Settings.Id = 1;
        db.Settings.Add(data.Settings);
        db.SaveChanges();
        transaction.Commit();
    }
}
