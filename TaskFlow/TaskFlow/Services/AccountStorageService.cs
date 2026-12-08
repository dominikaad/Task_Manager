using System;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using TaskFlow.Data;
using TaskFlow.Models;

namespace TaskFlow.Services;

/// <summary>Регистрация и вход в общей базе TaskFlow.</summary>
public static class AccountStorageService
{
    private const int Iterations = 210_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public static void Initialize()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
        PRAGMA foreign_keys = ON;
        CREATE TABLE IF NOT EXISTS Users (
        Id INTEGER PRIMARY KEY AUTOINCREMENT,
        Username TEXT NOT NULL COLLATE NOCASE UNIQUE,
        PasswordSalt TEXT NOT NULL,
        PasswordHash TEXT NOT NULL,
        CreatedAt TEXT NOT NULL,
        Theme TEXT NOT NULL DEFAULT 'Светлая',
        DateFormat TEXT NOT NULL DEFAULT 'dd.MM.yyyy',
        DefaultReminderMinutes INTEGER NOT NULL DEFAULT 15
        );
        CREATE TABLE IF NOT EXISTS Categories (
        Id INTEGER NOT NULL,
        UserId INTEGER NOT NULL,
        Name TEXT NOT NULL,
        Color TEXT NOT NULL DEFAULT '#6366F1',
        PRIMARY KEY (Id, UserId),
        UNIQUE (Name, UserId),
        FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
        );
        CREATE TABLE IF NOT EXISTS Tasks (
        Id INTEGER NOT NULL,
        UserId INTEGER NOT NULL,
        Title TEXT NOT NULL,
        Description TEXT NOT NULL DEFAULT '',
        Priority TEXT NOT NULL DEFAULT 'Средний',
        Status TEXT NOT NULL DEFAULT 'Новая',
        CreatedAt TEXT NOT NULL,
        Deadline TEXT NULL,
        StartDate TEXT NULL,
        CategoryId INTEGER NULL,
        ReminderAt TEXT NULL,
        PRIMARY KEY (Id, UserId),
        FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
        FOREIGN KEY (CategoryId, UserId) REFERENCES Categories(Id, UserId) ON DELETE SET NULL
        );
        CREATE TABLE IF NOT EXISTS Events (
        Id INTEGER NOT NULL,
        UserId INTEGER NOT NULL,
        Title TEXT NOT NULL,
        Description TEXT NOT NULL DEFAULT '',
        StartDateTime TEXT NOT NULL,
        EndDateTime TEXT NOT NULL,
        Location TEXT NOT NULL DEFAULT '',
        CategoryId INTEGER NULL,
        Color TEXT NOT NULL DEFAULT '#0EA5E9',
        ReminderAt TEXT NULL,
        PRIMARY KEY (Id, UserId),
        FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
        FOREIGN KEY (CategoryId, UserId) REFERENCES Categories(Id, UserId) ON DELETE SET NULL
        );
        CREATE TABLE IF NOT EXISTS Reminders (
        Id INTEGER NOT NULL,
        UserId INTEGER NOT NULL,
        Title TEXT NOT NULL,
        Message TEXT NOT NULL DEFAULT '',
        CreatedAt TEXT NOT NULL,
        IsRead INTEGER NOT NULL DEFAULT 0,
        ScheduledAt TEXT NULL,
        RelatedType TEXT NULL,
        RelatedId INTEGER NULL,
        PRIMARY KEY (Id, UserId),
        FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
        );
        CREATE INDEX IF NOT EXISTS IX_Tasks_UserId ON Tasks(UserId);
        CREATE INDEX IF NOT EXISTS IX_Events_UserId ON Events(UserId);
        CREATE INDEX IF NOT EXISTS IX_Reminders_UserId ON Reminders(UserId);
        CREATE INDEX IF NOT EXISTS IX_Categories_UserId ON Categories(UserId);
        ";
        command.ExecuteNonQuery();

        MigrateLegacyAccounts();
    }

    public static bool TryRegister(string username, string password, out AuthenticatedUser? user, out string error)
    {
        user = null;
        error = string.Empty;
        username = (username ?? string.Empty).Trim();
        if (username.Length < 2 || username.Length > 32)
        {
            error = "Имя пользователя должно содержать от 2 до 32 символов.";
            return false;
        }
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            error = "Пароль должен содержать не менее 8 символов.";
            return false;
        }

        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            using var count = connection.CreateCommand();
            count.Transaction = transaction;
            count.CommandText = "SELECT COUNT(*) FROM Users;";
            bool first = Convert.ToInt64(count.ExecuteScalar()) == 0;

            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = @"INSERT INTO Users(Username,PasswordSalt,PasswordHash,CreatedAt)
            VALUES($name,$salt,$hash,$created);
            SELECT last_insert_rowid();
            ";
            insert.Parameters.AddWithValue("$name", username);
            insert.Parameters.AddWithValue("$salt", Convert.ToBase64String(salt));
            insert.Parameters.AddWithValue("$hash", Convert.ToBase64String(HashPassword(password, salt)));
            insert.Parameters.AddWithValue("$created", DateTime.UtcNow.ToString("O"));
            long id = Convert.ToInt64(insert.ExecuteScalar());
            transaction.Commit();
            user = new AuthenticatedUser { Id = id, Username = username, IsFirstAccount = first };
            return true;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            error = "Пользователь с таким именем уже существует. Выберите другое имя.";
            return false;
        }
    }

    public static bool TryLogin(string username, string password, out AuthenticatedUser? user)
    {
        user = null;
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id,Username,PasswordSalt,PasswordHash FROM Users WHERE Username=$name COLLATE NOCASE LIMIT 1;";
        command.Parameters.AddWithValue("$name", (username ?? string.Empty).Trim());
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return false;
        long id = reader.GetInt64(0);
        string name = reader.GetString(1);
        byte[] salt, expected;
        try
        {
            salt = Convert.FromBase64String(reader.GetString(2));
            expected = Convert.FromBase64String(reader.GetString(3));
        }
        catch (FormatException) { return false;
        }
        if (!CryptographicOperations.FixedTimeEquals(HashPassword(password ?? string.Empty, salt), expected))
        return false;
        user = new AuthenticatedUser { Id = id, Username = name };
        return true;
    }

    public static bool TryChangeUsername(long userId, string newUsername, out string error)
    {
        error = string.Empty;
        newUsername = (newUsername ?? string.Empty).Trim();
        if (newUsername.Length < 2 || newUsername.Length > 32)
        {
            error = "Имя пользователя должно содержать от 2 до 32 символов.";
            return false;
        }
        try
        {
            using var connection = OpenConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "UPDATE Users SET Username=$name WHERE Id=$id;";
            command.Parameters.AddWithValue("$name", newUsername);
            command.Parameters.AddWithValue("$id", userId);
            return command.ExecuteNonQuery() == 1;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            error = "Это имя уже занято другим пользователем.";
            return false;
        }
    }

    public static bool TryChangePassword(long userId, string currentPassword, string newPassword, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8)
        {
            error = "Новый пароль должен содержать не менее 8 символов.";
            return false;
        }
        using var connection = OpenConnection();
        using var read = connection.CreateCommand();
        read.CommandText = "SELECT PasswordSalt,PasswordHash FROM Users WHERE Id=$id;";
        read.Parameters.AddWithValue("$id", userId);
        using var reader = read.ExecuteReader();
        if (!reader.Read()) { error = "Учётная запись не найдена.";
            return false;
        }
        byte[] salt = Convert.FromBase64String(reader.GetString(0));
        byte[] expected = Convert.FromBase64String(reader.GetString(1));
        reader.Close();
        if (!CryptographicOperations.FixedTimeEquals(HashPassword(currentPassword ?? string.Empty, salt), expected))
        {
            error = "Текущий пароль введён неверно.";
            return false;
        }
        byte[] newSalt = RandomNumberGenerator.GetBytes(SaltSize);
        using var update = connection.CreateCommand();
        update.CommandText = "UPDATE Users SET PasswordSalt=$salt,PasswordHash=$hash WHERE Id=$id;";
        update.Parameters.AddWithValue("$salt", Convert.ToBase64String(newSalt));
        update.Parameters.AddWithValue("$hash", Convert.ToBase64String(HashPassword(newPassword, newSalt)));
        update.Parameters.AddWithValue("$id", userId);
        return update.ExecuteNonQuery() == 1;
    }

    private static void MigrateLegacyAccounts()
    {
        string oldPath = DatabasePaths.AccountsDatabasePath;
        if (!System.IO.File.Exists(oldPath)) return;
        using var old = new SqliteConnection($"Data Source={oldPath};Mode=ReadOnly;");
        old.Open();
        using var check = old.CreateCommand();
        check.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='Users';";
        if (check.ExecuteScalar() is null) return;

        using var read = old.CreateCommand();
        read.CommandText = "SELECT Id,Username,PasswordSalt,PasswordHash,CreatedAt FROM Users;";
        using var reader = read.ExecuteReader();
        using var target = OpenConnection();
        while (reader.Read())
        {
            using var exists = target.CreateCommand();
            exists.CommandText = "SELECT 1 FROM Users WHERE Id=$id;";
            exists.Parameters.AddWithValue("$id", reader.GetInt64(0));
            if (exists.ExecuteScalar() is not null) continue;
            using var insert = target.CreateCommand();
            insert.CommandText = @"INSERT OR IGNORE INTO Users(Id,Username,PasswordSalt,PasswordHash,CreatedAt)
            VALUES($id,$name,$salt,$hash,$created);
            ";
            insert.Parameters.AddWithValue("$id", reader.GetInt64(0));
            insert.Parameters.AddWithValue("$name", reader.GetString(1));
            insert.Parameters.AddWithValue("$salt", reader.GetString(2));
            insert.Parameters.AddWithValue("$hash", reader.GetString(3));
            insert.Parameters.AddWithValue("$created", reader.GetString(4));
            insert.ExecuteNonQuery();
        }
    }

    private static byte[] HashPassword(string password, byte[] salt) =>
    Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);

    internal static SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection($"Data Source={DatabasePaths.DatabasePath};Foreign Keys=True;");
        connection.Open();
        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys=ON; PRAGMA journal_mode=WAL;";
        pragma.ExecuteNonQuery();
        return connection;
    }
}
