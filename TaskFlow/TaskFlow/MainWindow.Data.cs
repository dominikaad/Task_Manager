using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using TaskFlow.Models;
using TaskFlow.Services;
using TaskFlow.Views;

namespace TaskFlow;

public partial class MainWindow : Window
{
    private int NextTaskId() => _taskManager.GetNextTaskId();
    private int NextEventId() => _taskManager.GetNextEventId();
    private int NextCategoryId() => _taskManager.GetNextCategoryId();
    private void Save() { try { TaskStorageService.Save(_data);
        } catch (Exception ex) { MessageBox.Show("Не удалось сохранить данные: " + ex.Message, "TaskFlow", MessageBoxButton.OK, MessageBoxImage.Error);
    } }
    private string CategoryName(int? id) => _taskManager.GetCategoryName(id);
    private void RefreshAll()
    {
        RefreshCategories();
        RefreshTasks();
        RefreshEvents();
        RefreshCalendar();
        RefreshReminders();
        RefreshDashboard();
        RefreshStatistics();
        _userName.Text = _currentUser.Username;
        _reminderMinutes.Text = _data.Settings.DefaultReminderMinutes.ToString();
        ApplyTheme();
    }
    private void RefreshTasks()
    {
        IEnumerable<TaskItem> q = _data.Tasks;
        var s = _search.Text.Trim();
        if (s.Length > 0) q = q.Where(t => t.Title.Contains(s, StringComparison.OrdinalIgnoreCase) || t.Description.Contains(s, StringComparison.OrdinalIgnoreCase));
        var st = _statusFilter.SelectedItem?.ToString();
        if (!string.IsNullOrEmpty(st) && st != "Все статусы") q = q.Where(t => t.Status == st);
        var pr = _priorityFilter.SelectedItem?.ToString();
        if (!string.IsNullOrEmpty(pr) && pr != "Все приоритеты") q = q.Where(t => t.Priority == pr);
        var category = _categoryFilter.SelectedItem?.ToString();
        if (!string.IsNullOrEmpty(category) && category != "Все категории") q = q.Where(t => CategoryName(t.CategoryId) == category);
        var dateMode = _dateFilter.SelectedItem?.ToString();
        if (dateMode == "Просроченные") q = q.Where(t => t.IsOverdue);
        else if (dateMode == "Сегодня") q = q.Where(t => t.Deadline?.Date == DateTime.Today);
        else if (dateMode == "На этой неделе") q = q.Where(t => t.Deadline.HasValue && t.Deadline.Value.Date >= DateTime.Today && t.Deadline.Value.Date < DateTime.Today.AddDays(7));
        else if (dateMode == "Без срока") q = q.Where(t => !t.Deadline.HasValue);
        q = (_sort.SelectedIndex) switch { 1 => q.OrderBy(t => t.Deadline ?? DateTime.MaxValue), 2 => q.OrderByDescending(t => PriorityRank(t.Priority)), 3 => q.OrderBy(t => t.Status), _ => q.OrderByDescending(t => t.CreatedAt) };
        var visibleTasks = q.ToList();
        _tasksGrid.ItemsSource = visibleTasks;
        if (_taskCardsPanel != null)
        {
            _taskCardsPanel.Children.Clear();
            foreach (var task in visibleTasks)
            {
                var cardGrid = new Grid();
                cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
                cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var doneBox = new CheckBox { IsChecked = task.IsCompleted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4) };
                doneBox.Checked += (_, _) => { task.Status = "Выполнена";
                    Save();
                    RefreshAll();
                };
                doneBox.Unchecked += (_, _) => { if (task.Status == "Выполнена") task.Status = "Новая";
                    Save();
                    RefreshAll();
                };
                Grid.SetColumn(doneBox, 0);
                cardGrid.Children.Add(doneBox);
                var details = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                details.Children.Add(new TextBlock { Text = task.Title, FontSize = 17, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(30, 41, 59)), TextDecorations = task.IsCompleted ? TextDecorations.Strikethrough : null });
                details.Children.Add(new TextBlock { Text = $"{task.Priority} · {task.Status} · {CategoryName(task.CategoryId)} · Срок: {(task.Deadline.HasValue ? task.Deadline.Value.ToString("dd.MM.yyyy") : "не задан")}", FontSize = 14, Foreground = task.IsOverdue ? Brushes.IndianRed : new SolidColorBrush(Color.FromRgb(100, 116, 139)), Margin = new Thickness(0, 4, 0, 0) });
                if (!string.IsNullOrWhiteSpace(task.Description)) details.Children.Add(new TextBlock { Text = task.Description, FontSize = 14, Foreground = Brushes.Gray, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
                Grid.SetColumn(details, 1);
                cardGrid.Children.Add(details);
                var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                actions.Children.Add(Btn("Изменить", (_, _) => EditTask(task)));
                actions.Children.Add(Btn("Удалить", (_, _) => { if (MessageBox.Show($"Удалить задачу «{task.Title}»?", "Удаление", MessageBoxButton.YesNo) == MessageBoxResult.Yes) { _data.Tasks.Remove(task); Save(); RefreshAll(); } }));
                Grid.SetColumn(actions, 2);
                cardGrid.Children.Add(actions);
                _taskCardsPanel.Children.Add(new Border { Background = Brushes.White, CornerRadius = new CornerRadius(10), Padding = new Thickness(15), Margin = new Thickness(0, 0, 0, 10), Child = cardGrid });
            }
            if (visibleTasks.Count == 0) _taskCardsPanel.Children.Add(new TextBlock { Text = "Задачи не найдены. Измените параметры поиска или добавьте новую задачу.", FontSize = 15, Foreground = Brushes.Gray, Margin = new Thickness(8, 15, 8, 15), TextWrapping = TextWrapping.Wrap });
        }
        _totalTasksText.Text = _data.Tasks.Count.ToString();
        _activeTasksText.Text = _data.Tasks.Count(t => !t.IsCompleted && t.Status != "Отменена").ToString();
        _completedTasksText.Text = _data.Tasks.Count(t => t.IsCompleted).ToString();
        _overdueTasksText.Text = _data.Tasks.Count(t => t.IsOverdue).ToString();
        _tasksGrid.Columns.Clear();
        _tasksGrid.AutoGenerateColumns = false;
        AddCol(_tasksGrid, "Название", "Title");
        AddCol(_tasksGrid, "Описание", "Description");
        AddCol(_tasksGrid, "Категория", "CategoryId");
        AddCol(_tasksGrid, "Приоритет", "Priority");
        AddCol(_tasksGrid, "Статус", "Status");
        AddCol(_tasksGrid, "Срок", "DeadlineText");
        AddCol(_tasksGrid, "Просрочена", "IsOverdue");
    }
    private static int PriorityRank(string p) => p switch { "Критический" => 4, "Высокий" => 3, "Средний" => 2, _ => 1 };
    private static void AddCol(DataGrid g, string header, string path) => g.Columns.Add(new DataGridTextColumn { Header = header, Binding = new Binding(path), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
    private void RefreshEvents() { _eventsGrid.ItemsSource = null;
        _eventsGrid.ItemsSource = _data.Events.OrderBy(e => e.StartDateTime).ToList();
        _eventsGrid.Columns.Clear();
        _eventsGrid.AutoGenerateColumns = false;
        AddCol(_eventsGrid, "Название", "Title");
        AddCol(_eventsGrid, "Начало", "StartDateTime");
        AddCol(_eventsGrid, "Окончание", "EndDateTime");
        AddCol(_eventsGrid, "Место", "Location");
        AddCol(_eventsGrid, "Описание", "Description");
    }
    private void RefreshCalendar()
    {
        var d = (_calendarDate.SelectedDate ?? DateTime.Today).Date;
        _monthCalendar.DisplayDate = d;
        _monthCalendar.SelectedDate = d;
        _monthCalendar.Visibility = _calendarMode == "Месяц" ? Visibility.Visible : Visibility.Collapsed;
        var mode = _calendarMode;
        DateTime from = mode == "Неделя" ? d.AddDays(-(((int)d.DayOfWeek + 6) % 7)) : mode == "Месяц" ? new DateTime(d.Year, d.Month, 1) : d;
        DateTime to = mode == "Неделя" ? from.AddDays(7) : mode == "Месяц" ? from.AddMonths(1) : mode == "День" ? d.AddDays(1) : DateTime.MaxValue;
        var rows = new List<CalendarRow>();
        foreach (var t in _data.Tasks.Where(t => t.Deadline.HasValue && t.Deadline.Value.Date >= from.Date && t.Deadline.Value.Date < to.Date)) rows.Add(new CalendarRow { Id = t.Id, Тип = "Задача", Название = t.Title, Начало = t.Deadline!.Value, Окончание = t.Deadline.Value, Статус = t.Status, Цвет = t.Priority });
        foreach (var e in _data.Events.Where(e => e.StartDateTime >= from && e.StartDateTime < to)) rows.Add(new CalendarRow { Id = e.Id, Тип = "Событие", Название = e.Title, Начало = e.StartDateTime, Окончание = e.EndDateTime, Статус = e.Location, Цвет = e.Color });
        _calendarGrid.ItemsSource = rows.OrderBy(r => r.Начало).ToList();
        _calendarGrid.Columns.Clear();
        _calendarGrid.AutoGenerateColumns = false;
        AddCol(_calendarGrid, "Тип", "Тип");
        AddCol(_calendarGrid, "Название", "Название");
        AddCol(_calendarGrid, "Начало", "Начало");
        AddCol(_calendarGrid, "Окончание", "Окончание");
        AddCol(_calendarGrid, "Статус / место", "Статус");
    }
    private void RefreshCategories()
    {
        var current = _categoryFilter.SelectedItem?.ToString();
        _categoryFilter.ItemsSource = new[] { "Все категории" }.Concat(_data.Categories.Select(c => c.Name)).ToList();
        if (current != null && _categoryFilter.Items.Contains(current))
        _categoryFilter.SelectedItem = current;
        else
        _categoryFilter.SelectedIndex = 0;

        _categoriesGrid.ItemsSource = null;
        _categoriesGrid.ItemsSource = _data.Categories.ToList();
        _categoriesGrid.Columns.Clear();
        _categoriesGrid.AutoGenerateColumns = false;
        AddCol(_categoriesGrid, "Название", "Name");
        AddCol(_categoriesGrid, "Цвет (HEX)", "Color");
    }
    private void RefreshReminders() { _remindersGrid.ItemsSource = null;
        _remindersGrid.ItemsSource = _data.Notifications.OrderByDescending(n => n.CreatedAt).ToList();
        _remindersGrid.Columns.Clear();
        _remindersGrid.AutoGenerateColumns = false;
        AddCol(_remindersGrid, "Заголовок", "Title");
        AddCol(_remindersGrid, "Сообщение", "Message");
        AddCol(_remindersGrid, "Создано", "CreatedAt");
        AddCol(_remindersGrid, "Прочитано", "IsRead");
    }
    private void RefreshDashboard()
    {
        var today = DateTime.Today;
        _dashboardGreeting.Text = $"Добро пожаловать, {_currentUser.Username}!";
        _dashboardDate.Text = today.ToString("dddd, d MMMM yyyy", new System.Globalization.CultureInfo("ru-RU"));
        var todayTasks = _data.Tasks.Where(t => t.Deadline?.Date == today && t.Status != "Отменена")
        .OrderBy(t => t.IsCompleted).ThenBy(t => PriorityRank(t.Priority)).ToList();
        var todayEvents = _data.Events.Where(e => e.StartDateTime.Date == today).OrderBy(e => e.StartDateTime).ToList();

        _todayTasksPanel.Children.Clear();
        if (todayTasks.Count == 0) _todayTasksPanel.Children.Add(DashboardEmpty("На сегодня задач нет."));
        else foreach (var task in todayTasks)
        _todayTasksPanel.Children.Add(DashboardEntry(task.Title, $"{(task.IsCompleted ? "Выполнена" : task.Status)} · {task.Priority}", task.IsCompleted));

        _todayEventsPanel.Children.Clear();
        if (todayEvents.Count == 0) _todayEventsPanel.Children.Add(DashboardEmpty("На сегодня событий нет."));
        else foreach (var ev in todayEvents)
        {
            var time = $"{ev.StartDateTime:HH:mm}–{ev.EndDateTime:HH:mm}";
            var details = string.IsNullOrWhiteSpace(ev.Location) ? time : $"{time} · {ev.Location}";
            _todayEventsPanel.Children.Add(DashboardEntry(ev.Title, details));
        }
    }

    private static TextBlock DashboardEmpty(string message) => new()
    {
        Text = message,
        FontSize = 15,
        TextWrapping = TextWrapping.Wrap,
        Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)),
        Margin = new Thickness(0, 12, 0, 4)
    };

    private static Border DashboardEntry(string title, string details, bool completed = false)
    {
        var content = new StackPanel();
        content.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap,
            TextDecorations = completed ? TextDecorations.Strikethrough : null,
            Foreground = new SolidColorBrush(Color.FromRgb(30, 41, 59))
        });
        content.Children.Add(new TextBlock
        {
            Text = details,
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)),
            Margin = new Thickness(0, 3, 0, 0)
        });
        return new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(248, 250, 252)),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(11, 9, 11, 9),
            Margin = new Thickness(0, 10, 0, 0),
            Child = content
        };
    }
    private void RefreshStatistics()
    {
        int total = _data.Tasks.Count, done = _data.Tasks.Count(t => t.IsCompleted), active = _data.Tasks.Count(t => !t.IsCompleted && t.Status != "Отменена"), late = _data.Tasks.Count(t => t.IsOverdue);
        double pct = total == 0 ? 0 : done * 100.0 / total;
        var byCat = _data.Tasks.GroupBy(t => CategoryName(t.CategoryId)).Select(g => $"• {g.Key}: {g.Count()}");
        _statistics.Text =
        $"Всего задач: {total}\n" +
        $"Выполнено: {done}\n" +
        $"Активных: {active}\n" +
        $"Просрочено: {late}\n" +
        $"Процент выполнения: {pct:0.0}%\n\n" +
        "Распределение по категориям:\n" +
        (byCat.Any() ? string.Join("\n", byCat) : "Пока нет данных.") +
        $"\n\nВыполнено / не выполнено: {done} / {total - done}";
    }
}
