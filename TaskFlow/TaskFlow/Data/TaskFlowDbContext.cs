using Microsoft.EntityFrameworkCore;
using TaskFlow.Models;

namespace TaskFlow.Data;

public class TaskFlowDbContext : DbContext
{
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<CalendarEvent> Events => Set<CalendarEvent>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<NotificationItem> Notifications => Set<NotificationItem>();
    public DbSet<AppSettings> Settings => Set<AppSettings>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseSqlite($"Data Source={DatabasePaths.UserDatabasePath}");
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<TaskItem>().Ignore(x => x.IsCompleted);
        model.Entity<TaskItem>().Ignore(x => x.IsOverdue);
        model.Entity<TaskItem>().Ignore(x => x.StatusText);
        model.Entity<TaskItem>().Ignore(x => x.DeadlineText);
        model.Entity<TaskItem>().Ignore(x => x.DeadlineStatusText);
    }
}
