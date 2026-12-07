
PRAGMA foreign_keys = ON;
CREATE TABLE Users (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL COLLATE NOCASE UNIQUE,
    PasswordSalt TEXT NOT NULL,
    PasswordHash TEXT NOT NULL,
    CreatedAt TEXT NOT NULL,
    Theme TEXT NOT NULL DEFAULT 'Светлая',
    DateFormat TEXT NOT NULL DEFAULT 'dd.MM.yyyy',
    DefaultReminderMinutes INTEGER NOT NULL DEFAULT 15
);
CREATE TABLE Categories (
    Id INTEGER NOT NULL,
    UserId INTEGER NOT NULL,
    Name TEXT NOT NULL,
    Color TEXT NOT NULL DEFAULT '#6366F1',
    PRIMARY KEY (Id, UserId),
    UNIQUE (Name, UserId),
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
);
CREATE TABLE Tasks (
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
CREATE TABLE Events (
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
CREATE TABLE Reminders (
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
CREATE INDEX IX_Tasks_UserId ON Tasks(UserId);
CREATE INDEX IX_Events_UserId ON Events(UserId);
CREATE INDEX IX_Reminders_UserId ON Reminders(UserId);
CREATE INDEX IX_Categories_UserId ON Categories(UserId);
