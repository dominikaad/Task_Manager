using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskFlow.Models;

public class TaskItem : INotifyPropertyChanged
{
    private string _title = "";
    private string _description = "";
    private string _priority = "Средний";
    private string _status = "Новая";
    private DateTime _createdAt = DateTime.Now;
    private DateTime? _deadline;
    private DateTime? _startDate;
    private int? _categoryId;
    private DateTime? _reminderAt;

    public int Id { get; set; }
    public long UserId { get; set; }
    public string Title { get => _title; set { _title = value; Changed(); } }
    public string Description { get => _description; set { _description = value; Changed(); } }
    public string Priority { get => _priority; set { _priority = value; Changed(); } }
    public string Status { get => _status; set { _status = value; Changed(); Changed(nameof(IsCompleted)); Changed(nameof(IsOverdue)); } }
    public DateTime CreatedAt { get => _createdAt; set { _createdAt = value; Changed(); } }
    public DateTime? Deadline { get => _deadline; set { _deadline = value; Changed(); Changed(nameof(IsOverdue)); } }
    public DateTime? StartDate { get => _startDate; set { _startDate = value; Changed(); } }
    public int? CategoryId { get => _categoryId; set { _categoryId = value; Changed(); } }
    public DateTime? ReminderAt { get => _reminderAt; set { _reminderAt = value; Changed(); } }
    [NotMapped]
    public bool IsCompleted { get => Status == "Выполнена"; set => Status = value ? "Выполнена" : "В процессе"; }
    [NotMapped]
    public bool IsOverdue => Deadline.HasValue && Deadline.Value.Date < DateTime.Today && !IsCompleted && Status != "Отменена";
    [NotMapped]
    public string StatusText => Status;
    [NotMapped]
    public string DeadlineText => Deadline?.ToString("dd.MM.yyyy") ?? "Без срока";
    [NotMapped]
    public string DeadlineStatusText => IsCompleted ? "Выполнена" : IsOverdue ? "Просрочена" : Deadline.HasValue ? $"Срок: {Deadline:dd.MM.yyyy}" : "Без срока";
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
