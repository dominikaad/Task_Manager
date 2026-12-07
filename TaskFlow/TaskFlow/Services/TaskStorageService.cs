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
    /// <summary>
    /// Выбирает личную базу вошедшего пользователя. Для первого аккаунта переносит
    /// прежнюю общую БД/JSON, если они существуют; для остальных создаёт копию seed-БД.
    /// </summary>
    public static void InitializeForUser(long userId, bool isFirstAccount)
    {
        DatabasePaths.SelectUser(userId);
        Directory.CreateDirectory(DatabasePaths.UserDataDirectory);
        string userDatabase = DatabasePaths.UserDatabasePath;
        if (File.Exists(userDatabase)) return;

        if (isFirstAccount && File.Exists(DatabasePaths.LegacySingleUserDatabasePath))
        {
            File.Copy(DatabasePaths.LegacySingleUserDatabasePath, userDatabase, overwrite: false);
        }
        else if (isFirstAccount && File.Exists(DatabasePaths.LegacyJsonPath))
        {
            using (var db = new TaskFlowDbContext()) db.Database.EnsureCreated();
            ImportLegacyJson(DatabasePaths.LegacyJsonPath);
            return;
        }
        else if (File.Exists(DatabasePaths.SeedDatabasePath))
        {
            File.Copy(DatabasePaths.SeedDatabasePath, userDatabase, overwrite: false);
        }
        else
        {
            using var db = new TaskFlowDbContext();
            db.Database.EnsureCreated();
        }

        using var check = new TaskFlowDbContext();
        check.Database.EnsureCreated();
    }

    public static AppData Load()
    {
        if (!File.Exists(DatabasePaths.UserDatabasePath))
            throw new InvalidOperationException("Личная база пользователя ещё не инициализирована.");

        using var db = new TaskFlowDbContext();
        db.Database.EnsureCreated();
        return ReadData(db);
    }

    private static void ImportLegacyJson(string legacyJsonPath)
    {
        var json = File.ReadAllText(legacyJsonPath);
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
        if (string.IsNullOrWhiteSpace(DatabasePaths.UserDatabasePath) || !File.Exists(DatabasePaths.UserDatabasePath))
            throw new InvalidOperationException("Нельзя сохранить данные: личная база пользователя не выбрана.");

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
