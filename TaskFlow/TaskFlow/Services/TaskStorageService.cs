using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;
using TaskFlow.Data;
using TaskFlow.Models;

namespace TaskFlow.Services;

public class AppData
{
    public List<TaskItem> Tasks { get;
        set;
    } = new();
    public List<CalendarEvent> Events { get;
        set;
    } = new();
    public List<Category> Categories { get;
        set;
    } = new();
    public List<NotificationItem> Notifications { get;
        set;
    } = new();
    public AppSettings Settings { get;
        set;
    } = new();
}

public static class TaskStorageService
{
    public static void InitializeForUser(long userId, bool isFirstAccount)
    {
        DatabasePaths.SelectUser(userId);
        using var connection = AccountStorageService.OpenConnection();
        EnsureUserExists(connection, userId);

        if (GetCount(connection, "Tasks", userId) + GetCount(connection, "Events", userId) +
        GetCount(connection, "Categories", userId) == 0)
        {
            string legacyUserDb = Path.Combine(DatabasePaths.UsersDirectory, $"user_{userId}.db");
            if (File.Exists(legacyUserDb))
            ImportDatabase(legacyUserDb, userId);
            else if (isFirstAccount && File.Exists(DatabasePaths.LegacySingleUserDatabasePath))
            ImportDatabase(DatabasePaths.LegacySingleUserDatabasePath, userId);
        }

        if (GetCount(connection, "Categories", userId) == 0)
        InsertDefaultCategories(connection, userId);
    }

    public static AppData Load()
    {
        long userId = DatabasePaths.ActiveUserId;
        using var connection = AccountStorageService.OpenConnection();
        var data = new AppData();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = @"SELECT Id,Title,Description,Priority,Status,CreatedAt,Deadline,StartDate,CategoryId,ReminderAt
            FROM Tasks WHERE UserId=$user ORDER BY Id;
            ";
            command.Parameters.AddWithValue("$user", userId);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                data.Tasks.Add(new TaskItem
                {
                    Id = reader.GetInt32(0), UserId = userId, Title = reader.GetString(1),
                    Description = reader.GetString(2), Priority = reader.GetString(3), Status = reader.GetString(4),
                    CreatedAt = ParseDate(reader.GetString(5)), Deadline = NullableDate(reader, 6),
                    StartDate = NullableDate(reader, 7), CategoryId = reader.IsDBNull(8) ? null : reader.GetInt32(8),
                    ReminderAt = NullableDate(reader, 9)
                });
            }
        }
        using (var command = connection.CreateCommand())
        {
            command.CommandText = @"SELECT Id,Title,Description,StartDateTime,EndDateTime,Location,CategoryId,Color,ReminderAt
            FROM Events WHERE UserId=$user ORDER BY Id;
            ";
            command.Parameters.AddWithValue("$user", userId);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                data.Events.Add(new CalendarEvent
                {
                    Id = reader.GetInt32(0), UserId = userId, Title = reader.GetString(1),
                    Description = reader.GetString(2), StartDateTime = ParseDate(reader.GetString(3)),
                    EndDateTime = ParseDate(reader.GetString(4)), Location = reader.GetString(5),
                    CategoryId = reader.IsDBNull(6) ? null : reader.GetInt32(6), Color = reader.GetString(7),
                    ReminderAt = NullableDate(reader, 8)
                });
            }
        }
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT Id,Name,Color FROM Categories WHERE UserId=$user ORDER BY Id;";
            command.Parameters.AddWithValue("$user", userId);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            data.Categories.Add(new Category { Id = reader.GetInt32(0), UserId = userId, Name = reader.GetString(1), Color = reader.GetString(2) });
        }
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT Id,Title,Message,CreatedAt,IsRead FROM Reminders WHERE UserId=$user AND RelatedType IS NULL ORDER BY Id;";
            command.Parameters.AddWithValue("$user", userId);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            data.Notifications.Add(new NotificationItem
            {
                Id = reader.GetInt32(0), UserId = userId, Title = reader.GetString(1),
                Message = reader.GetString(2), CreatedAt = ParseDate(reader.GetString(3)), IsRead = reader.GetInt64(4) != 0
            });
        }
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT Username,Theme,DateFormat,DefaultReminderMinutes FROM Users WHERE Id=$user;";
            command.Parameters.AddWithValue("$user", userId);
            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                data.Settings = new AppSettings
                {
                    Id = 1, UserName = reader.GetString(0), Theme = reader.GetString(1),
                    DateFormat = reader.GetString(2), DefaultReminderMinutes = reader.GetInt32(3)
                };
            }
        }
        return data;
    }

    public static void Save(AppData data)
    {
        long userId = DatabasePaths.ActiveUserId;
        using var connection = AccountStorageService.OpenConnection();
        using var transaction = connection.BeginTransaction();

        Execute(connection, transaction, "DELETE FROM Tasks WHERE UserId=$user;", userId);
        Execute(connection, transaction, "DELETE FROM Events WHERE UserId=$user;", userId);
        Execute(connection, transaction, "DELETE FROM Reminders WHERE UserId=$user;", userId);
        Execute(connection, transaction, "DELETE FROM Categories WHERE UserId=$user;", userId);

        foreach (var category in data.Categories)
        {
            category.UserId = userId;
            using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = "INSERT INTO Categories(Id,UserId,Name,Color) VALUES($id,$user,$name,$color);";
            cmd.Parameters.AddWithValue("$id", category.Id);
            cmd.Parameters.AddWithValue("$user", userId);
            cmd.Parameters.AddWithValue("$name", category.Name);
            cmd.Parameters.AddWithValue("$color", category.Color);
            cmd.ExecuteNonQuery();
        }
        foreach (var task in data.Tasks)
        {
            task.UserId = userId;
            using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = @"INSERT INTO Tasks(Id,UserId,Title,Description,Priority,Status,CreatedAt,Deadline,StartDate,CategoryId,ReminderAt)
            VALUES($id,$user,$title,$description,$priority,$status,$created,$deadline,$start,$category,$reminder);
            ";
            cmd.Parameters.AddWithValue("$id", task.Id);
            cmd.Parameters.AddWithValue("$user", userId);
            cmd.Parameters.AddWithValue("$title", task.Title);
            cmd.Parameters.AddWithValue("$description", task.Description);
            cmd.Parameters.AddWithValue("$priority", task.Priority);
            cmd.Parameters.AddWithValue("$status", task.Status);
            cmd.Parameters.AddWithValue("$created", task.CreatedAt.ToString("O"));
            AddNullableDate(cmd, "$deadline", task.Deadline);
            AddNullableDate(cmd, "$start", task.StartDate);
            AddNullableInt(cmd, "$category", task.CategoryId);
            AddNullableDate(cmd, "$reminder", task.ReminderAt);
            cmd.ExecuteNonQuery();
        }
        foreach (var ev in data.Events)
        {
            ev.UserId = userId;
            using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = @"INSERT INTO Events(Id,UserId,Title,Description,StartDateTime,EndDateTime,Location,CategoryId,Color,ReminderAt)
            VALUES($id,$user,$title,$description,$start,$end,$location,$category,$color,$reminder);
            ";
            cmd.Parameters.AddWithValue("$id", ev.Id);
            cmd.Parameters.AddWithValue("$user", userId);
            cmd.Parameters.AddWithValue("$title", ev.Title);
            cmd.Parameters.AddWithValue("$description", ev.Description);
            cmd.Parameters.AddWithValue("$start", ev.StartDateTime.ToString("O"));
            cmd.Parameters.AddWithValue("$end", ev.EndDateTime.ToString("O"));
            cmd.Parameters.AddWithValue("$location", ev.Location);
            AddNullableInt(cmd, "$category", ev.CategoryId);
            cmd.Parameters.AddWithValue("$color", ev.Color);
            AddNullableDate(cmd, "$reminder", ev.ReminderAt);
            cmd.ExecuteNonQuery();
        }
        foreach (var reminder in data.Notifications)
        {
            reminder.UserId = userId;
            using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = @"INSERT INTO Reminders(Id,UserId,Title,Message,CreatedAt,IsRead)
            VALUES($id,$user,$title,$message,$created,$read);
            ";
            cmd.Parameters.AddWithValue("$id", reminder.Id);
            cmd.Parameters.AddWithValue("$user", userId);
            cmd.Parameters.AddWithValue("$title", reminder.Title);
            cmd.Parameters.AddWithValue("$message", reminder.Message);
            cmd.Parameters.AddWithValue("$created", reminder.CreatedAt.ToString("O"));
            cmd.Parameters.AddWithValue("$read", reminder.IsRead ? 1 : 0);
            cmd.ExecuteNonQuery();
        }

        int nextReminderId = data.Notifications.Count == 0 ? 1 : data.Notifications.Max(x => x.Id) + 1;
        foreach (var task in data.Tasks.Where(x => x.ReminderAt.HasValue))
        {
            using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = @"INSERT INTO Reminders(Id,UserId,Title,Message,CreatedAt,IsRead,ScheduledAt,RelatedType,RelatedId)
            VALUES($id,$user,'Напоминание о задаче',$message,$created,0,$scheduled,'Task',$related);
            ";
            cmd.Parameters.AddWithValue("$id", nextReminderId++);
            cmd.Parameters.AddWithValue("$user", userId);
            cmd.Parameters.AddWithValue("$message", task.Title);
            cmd.Parameters.AddWithValue("$created", DateTime.Now.ToString("O"));
            cmd.Parameters.AddWithValue("$scheduled", task.ReminderAt!.Value.ToString("O"));
            cmd.Parameters.AddWithValue("$related", task.Id);
            cmd.ExecuteNonQuery();
        }
        foreach (var ev in data.Events.Where(x => x.ReminderAt.HasValue))
        {
            using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = @"INSERT INTO Reminders(Id,UserId,Title,Message,CreatedAt,IsRead,ScheduledAt,RelatedType,RelatedId)
            VALUES($id,$user,'Напоминание о событии',$message,$created,0,$scheduled,'Event',$related);
            ";
            cmd.Parameters.AddWithValue("$id", nextReminderId++);
            cmd.Parameters.AddWithValue("$user", userId);
            cmd.Parameters.AddWithValue("$message", ev.Title);
            cmd.Parameters.AddWithValue("$created", DateTime.Now.ToString("O"));
            cmd.Parameters.AddWithValue("$scheduled", ev.ReminderAt!.Value.ToString("O"));
            cmd.Parameters.AddWithValue("$related", ev.Id);
            cmd.ExecuteNonQuery();
        }

        using (var cmd = connection.CreateCommand())
        {
            cmd.Transaction = transaction;
            cmd.CommandText = "UPDATE Users SET Theme=$theme,DateFormat=$format,DefaultReminderMinutes=$minutes WHERE Id=$user;";
            cmd.Parameters.AddWithValue("$theme", data.Settings.Theme);
            cmd.Parameters.AddWithValue("$format", data.Settings.DateFormat);
            cmd.Parameters.AddWithValue("$minutes", data.Settings.DefaultReminderMinutes);
            cmd.Parameters.AddWithValue("$user", userId);
            cmd.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    private static void EnsureUserExists(SqliteConnection connection, long userId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Users WHERE Id=$id;";
        command.Parameters.AddWithValue("$id", userId);
        if (Convert.ToInt64(command.ExecuteScalar()) == 0)
        throw new InvalidOperationException("Учётная запись не найдена в общей базе данных.");
    }

    private static long GetCount(SqliteConnection connection, string table, long userId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM {table} WHERE UserId=$user;";
        command.Parameters.AddWithValue("$user", userId);
        return Convert.ToInt64(command.ExecuteScalar());
    }

    private static void InsertDefaultCategories(SqliteConnection connection, long userId)
    {
        string[,] items = { { "Работа", "#6366F1" }, { "Учёба", "#0EA5E9" }, { "Личное", "#16A34A" }, { "Спорт", "#F97316" }, { "Отдых", "#A855F7" } };
        using var transaction = connection.BeginTransaction();
        for (int i = 0; i < items.GetLength(0); i++)
        {
            using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = "INSERT OR IGNORE INTO Categories(Id,UserId,Name,Color) VALUES($id,$user,$name,$color);";
            cmd.Parameters.AddWithValue("$id", i + 1);
            cmd.Parameters.AddWithValue("$user", userId);
            cmd.Parameters.AddWithValue("$name", items[i, 0]);
            cmd.Parameters.AddWithValue("$color", items[i, 1]);
            cmd.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    private static void ImportDatabase(string sourcePath, long userId)
    {
        using var connection = AccountStorageService.OpenConnection();
        using (var attach = connection.CreateCommand())
        {
            attach.CommandText = "ATTACH DATABASE $path AS legacy;";
            attach.Parameters.AddWithValue("$path", sourcePath);
            attach.ExecuteNonQuery();
        }
        try
        {
            using var transaction = connection.BeginTransaction();
            // Category IDs are kept local to each user (composite primary keys).
            if (HasTable(connection, "legacy", "Categories"))
            ExecuteLegacy(connection, transaction, @"INSERT OR IGNORE INTO Categories(Id,UserId,Name,Color)
            SELECT Id,$user,Name,Color FROM legacy.Categories;
            ", userId);
            if (HasTable(connection, "legacy", "Tasks"))
            ExecuteLegacy(connection, transaction, @"INSERT OR IGNORE INTO Tasks(Id,UserId,Title,Description,Priority,Status,CreatedAt,Deadline,StartDate,CategoryId,ReminderAt)
            SELECT Id,$user,Title,Description,Priority,Status,CreatedAt,Deadline,StartDate,CategoryId,ReminderAt FROM legacy.Tasks;
            ", userId);
            if (HasTable(connection, "legacy", "Events"))
            ExecuteLegacy(connection, transaction, @"INSERT OR IGNORE INTO Events(Id,UserId,Title,Description,StartDateTime,EndDateTime,Location,CategoryId,Color,ReminderAt)
            SELECT Id,$user,Title,Description,StartDateTime,EndDateTime,Location,CategoryId,Color,ReminderAt FROM legacy.Events;
            ", userId);
            if (HasTable(connection, "legacy", "Notifications"))
            ExecuteLegacy(connection, transaction, @"INSERT OR IGNORE INTO Reminders(Id,UserId,Title,Message,CreatedAt,IsRead)
            SELECT Id,$user,Title,Message,CreatedAt,IsRead FROM legacy.Notifications;
            ", userId);
            if (HasTable(connection, "legacy", "Settings"))
            {
                using var settings = connection.CreateCommand();
                settings.Transaction = transaction;
                settings.CommandText = @"UPDATE Users SET
                Theme=COALESCE((SELECT Theme FROM legacy.Settings LIMIT 1),'Светлая'),
                DateFormat=COALESCE((SELECT DateFormat FROM legacy.Settings LIMIT 1),'dd.MM.yyyy'),
                DefaultReminderMinutes=COALESCE((SELECT DefaultReminderMinutes FROM legacy.Settings LIMIT 1),15)
                WHERE Id=$user;
                ";
                settings.Parameters.AddWithValue("$user", userId);
                settings.ExecuteNonQuery();
            }
            transaction.Commit();
        }
        finally
        {
            using var detach = connection.CreateCommand();
            detach.CommandText = "DETACH DATABASE legacy;";
            detach.ExecuteNonQuery();
        }
    }

    private static bool HasTable(SqliteConnection connection, string schema, string table)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT 1 FROM {schema}.sqlite_master WHERE type='table' AND name=$name;";
        command.Parameters.AddWithValue("$name", table);
        return command.ExecuteScalar() is not null;
    }

    private static void ExecuteLegacy(SqliteConnection connection, SqliteTransaction transaction, string sql, long userId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.Parameters.AddWithValue("$user", userId);
        command.ExecuteNonQuery();
    }

    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql, long userId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.Parameters.AddWithValue("$user", userId);
        command.ExecuteNonQuery();
    }

    private static DateTime ParseDate(string value) =>
    DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var result) ? result : DateTime.MinValue;

    private static DateTime? NullableDate(SqliteDataReader reader, int ordinal) =>
    reader.IsDBNull(ordinal) ? null : ParseDate(reader.GetString(ordinal));

    private static void AddNullableDate(SqliteCommand command, string name, DateTime? value) =>
    command.Parameters.AddWithValue(name, value.HasValue ? value.Value.ToString("O") : DBNull.Value);

    private static void AddNullableInt(SqliteCommand command, string name, int? value) =>
    command.Parameters.AddWithValue(name, value.HasValue ? value.Value : DBNull.Value);
}
