using CommunityToolkit.Mvvm.ComponentModel;
using TaskFlow.Models;

namespace TaskFlow.ViewModels;

/// <summary>MVVM-представление задачи для дальнейшего расширения интерфейса.</summary>
public partial class TaskViewModel : ObservableObject
{
    [ObservableProperty] private TaskItem model;
    public TaskViewModel(TaskItem model) => this.model = model;
    public string Title { get => Model.Title; set { Model.Title=value; OnPropertyChanged(); } }
    public string Status { get => Model.Status; set { Model.Status=value; OnPropertyChanged(); OnPropertyChanged(nameof(IsCompleted)); } }
    public bool IsCompleted => Model.IsCompleted;
}
