using System;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using TaskFlow.Data;
using TaskFlow.Models;

namespace TaskFlow.Services;

/// <summary>Хранит учётные записи отдельно от личных баз задач и событий.</summary>
public static class AccountStorageService
{
    private const int Iterations = 210_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public static void Initialize()
    {
        System.IO.Directory.CreateDirectory(DatabasePaths.UserDataDirectory);
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
CREATE TABLE IF NOT EXISTS Users (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL COLLATE NOCASE UNIQUE,
    PasswordSalt TEXT NOT NULL,
    PasswordHash TEXT NOT NULL,
    CreatedAt TEXT NOT NULL
);";
        command.ExecuteNonQuery();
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
            using var countCommand = connection.CreateCommand();
            countCommand.Transaction = transaction;
            countCommand.CommandText = "SELECT COUNT(*) FROM Users;";
            bool isFirst = Convert.ToInt64(countCommand.ExecuteScalar()) == 0;

            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = HashPassword(password, salt);
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"INSERT INTO Users (Username, PasswordSalt, PasswordHash, CreatedAt)
VALUES ($username, $salt, $hash, $createdAt);
SELECT last_insert_rowid();";
            command.Parameters.AddWithValue("$username", username);
            command.Parameters.AddWithValue("$salt", Convert.ToBase64String(salt));
            command.Parameters.AddWithValue("$hash", Convert.ToBase64String(hash));
            command.Parameters.AddWithValue("$createdAt", DateTime.UtcNow.ToString("O"));
            long id = Convert.ToInt64(command.ExecuteScalar());
            transaction.Commit();

            user = new AuthenticatedUser { Id = id, Username = username, IsFirstAccount = isFirst };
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
        username = (username ?? string.Empty).Trim();
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Username, PasswordSalt, PasswordHash FROM Users WHERE Username = $username COLLATE NOCASE LIMIT 1;";
        command.Parameters.AddWithValue("$username", username);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return false;

        long id = reader.GetInt64(0);
        string storedName = reader.GetString(1);
        byte[] salt;
        byte[] expectedHash;
        try
        {
            salt = Convert.FromBase64String(reader.GetString(2));
            expectedHash = Convert.FromBase64String(reader.GetString(3));
        }
        catch (FormatException) { return false; }

        byte[] actualHash = HashPassword(password ?? string.Empty, salt);
        if (!CryptographicOperations.FixedTimeEquals(actualHash, expectedHash)) return false;
        user = new AuthenticatedUser { Id = id, Username = storedName };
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
            command.CommandText = "UPDATE Users SET Username = $username WHERE Id = $id;";
            command.Parameters.AddWithValue("$username", newUsername);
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
        read.CommandText = "SELECT PasswordSalt, PasswordHash FROM Users WHERE Id = $id;";
        read.Parameters.AddWithValue("$id", userId);
        using var reader = read.ExecuteReader();
        if (!reader.Read()) { error = "Учётная запись не найдена."; return false; }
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
        update.CommandText = "UPDATE Users SET PasswordSalt = $salt, PasswordHash = $hash WHERE Id = $id;";
        update.Parameters.AddWithValue("$salt", Convert.ToBase64String(newSalt));
        update.Parameters.AddWithValue("$hash", Convert.ToBase64String(HashPassword(newPassword, newSalt)));
        update.Parameters.AddWithValue("$id", userId);
        return update.ExecuteNonQuery() == 1;
    }

    private static byte[] HashPassword(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);

    private static SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection($"Data Source={DatabasePaths.AccountsDatabasePath};");
        connection.Open();
        return connection;
    }
}
