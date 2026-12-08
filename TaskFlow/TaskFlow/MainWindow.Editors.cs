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
    private void ApplyTheme()
    {
        bool dark = _data.Settings.Theme == "Тёмная";
        Background = new SolidColorBrush(dark ? ThemeStyler.DarkBackground : Color.FromRgb(244, 246, 250));
        Root.Background = Background;
        ThemeStyler.Apply(Root, dark);
        if (_pages.TryGetValue("Календарь", out var calendarPage) && calendarPage is CalendarWindow calendar)
        calendar.ApplyTheme(dark);
    }
    private void EditTask(TaskItem? task, DateTime? defaultDate = null)
    {
        var title = Field("Название", task?.Title ?? "");
        var desc = Field("Описание", task?.Description ?? "", true);
        var priority = Combo(new[] { "Низкий", "Средний", "Высокий", "Критический" });
        priority.SelectedItem = task?.Priority ?? "Средний";
        var status = Combo(new[] { "Новая", "В процессе", "Выполнена", "Отменена" });
        status.SelectedItem = task?.Status ?? "Новая";
        var due = new DatePicker { SelectedDate = task?.Deadline ?? defaultDate, FontSize = 15, Margin = new Thickness(4) };
        var start = new DatePicker { SelectedDate = task?.StartDate, FontSize = 15, Margin = new Thickness(4) };
        var cat = Combo(new[] { "Без категории" }.Concat(_data.Categories.Select(c => c.Name)));
        cat.SelectedItem = CategoryName(task?.CategoryId);
        var reminder = new ReminderPicker(task?.ReminderAt, task?.Deadline ?? defaultDate);
        var panel = DialogPanel(("Название", title), ("Описание", desc), ("Приоритет", priority), ("Статус", status), ("Дата начала", start), ("Срок выполнения", due), ("Категория", cat), ("", reminder));
        if (!ShowDialog("Задача", panel)) return;
        if (string.IsNullOrWhiteSpace(title.Text)) { MessageBox.Show("Название обязательно.");
            return;
        }
        if (!reminder.TryGetValue(out var reminderAt, out var reminderError)) { MessageBox.Show(reminderError, "Некорректное напоминание", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (!reminderAt.HasValue && due.SelectedDate.HasValue && _data.Settings.DefaultReminderMinutes > 0) reminderAt = due.SelectedDate.Value.Date.AddHours(9).AddMinutes(-_data.Settings.DefaultReminderMinutes);
        bool isNew = task == null;
        if (isNew) { task = new TaskItem { Id = NextTaskId(), CreatedAt = DateTime.Now };
            _data.Tasks.Add(task);
        }
        task.Title = title.Text.Trim();
        task.Description = desc.Text;
        task.Priority = priority.SelectedItem?.ToString() ?? "Средний";
        task.Status = status.SelectedItem?.ToString() ?? "Новая";
        task.StartDate = start.SelectedDate;
        task.Deadline = due.SelectedDate;
        task.CategoryId = _data.Categories.FirstOrDefault(c => c.Name == cat.SelectedItem?.ToString())?.Id;
        task.ReminderAt = reminderAt;
        Save();
        RefreshAll();
    }
    private void EditEvent(CalendarEvent? ev, DateTime? defaultDate = null)
    {
        var title = Field("Название", ev?.Title ?? "");
        var desc = Field("Описание", ev?.Description ?? "", true);
        var date = new DatePicker { SelectedDate = ev?.StartDateTime.Date ?? defaultDate ?? DateTime.Today, FontSize = 15, Margin = new Thickness(4) };
        var start = Field("Время начала (HH:mm)", (ev?.StartDateTime ?? (defaultDate ?? DateTime.Today).AddHours(9)).ToString("HH:mm"));
        var end = Field("Время окончания (HH:mm)", (ev?.EndDateTime ?? (defaultDate ?? DateTime.Today).AddHours(10)).ToString("HH:mm"));
        var location = Field("Место", ev?.Location ?? "");
        var color = Field("Цвет HEX", ev?.Color ?? "#0EA5E9");
        var cat = Combo(new[] { "Без категории" }.Concat(_data.Categories.Select(c => c.Name)));
        cat.SelectedItem = CategoryName(ev?.CategoryId);
        var reminder = new ReminderPicker(ev?.ReminderAt, ev?.StartDateTime.Date ?? defaultDate);
        var panel = DialogPanel(("Название", title), ("Описание", desc), ("Дата", date), ("Время начала", start), ("Время окончания", end), ("Место", location), ("Цвет HEX", color), ("Категория", cat), ("", reminder));
        if (!ShowDialog("Календарное событие", panel)) return;
        if (string.IsNullOrWhiteSpace(title.Text) || !TimeSpan.TryParse(start.Text, out var ts) || !TimeSpan.TryParse(end.Text, out var te)) { MessageBox.Show("Проверьте название и формат времени HH:mm.");
            return;
        }
        if (!reminder.TryGetValue(out var reminderAt, out var reminderError)) { MessageBox.Show(reminderError, "Некорректное напоминание", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (!date.SelectedDate.HasValue) { MessageBox.Show("Выберите дату события.");
            return;
        }
        var begin = date.SelectedDate.Value.Date + ts;
        var finish = date.SelectedDate.Value.Date + te;
        if (!reminderAt.HasValue && _data.Settings.DefaultReminderMinutes > 0) reminderAt = begin.AddMinutes(-_data.Settings.DefaultReminderMinutes);
        if (finish <= begin) { MessageBox.Show("Окончание должно быть позже начала.");
            return;
        }
        if (ev == null) { ev = new CalendarEvent { Id = NextEventId() };
            _data.Events.Add(ev);
        }
        ev.Title = title.Text.Trim();
        ev.Description = desc.Text;
        ev.StartDateTime = begin;
        ev.EndDateTime = finish;
        ev.Location = location.Text;
        if (!System.Text.RegularExpressions.Regex.IsMatch(color.Text, @"^#[0-9A-Fa-f]{6}$")) { MessageBox.Show("Цвет должен быть в формате #RRGGBB.");
            return;
        }
        ev.Color = color.Text;
        ev.CategoryId = _data.Categories.FirstOrDefault(c => c.Name == cat.SelectedItem?.ToString())?.Id;
        ev.ReminderAt = reminderAt;
        Save();
        RefreshAll();
    }
    private static TextBox Field(string label, string value, bool multiline = false) => new() { Text = value, Width = 320, Height = multiline ? 65 : 34, FontSize = 15, AcceptsReturn = multiline, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4) };
    private static StackPanel DialogPanel(params (string, Control)[] fields) { var p = new StackPanel { Margin = new Thickness(12) };
        foreach (var f in fields) { p.Children.Add(new TextBlock { Text = f.Item1, FontSize = 15, Margin = new Thickness(4, 5, 4, 0) });
            p.Children.Add(f.Item2);
        } return p;
    }
    private bool ShowDialog(string title, UIElement content)
    {
        var w = new Window { Title = title, Owner = this, Width = 430, SizeToContent = SizeToContent.Height, WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize, Content = new StackPanel { Children = { new ScrollViewer { MaxHeight = 650, Content = content }, new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Children = { } } } } };
        var root = (StackPanel)w.Content;
        var buttons = (StackPanel)root.Children[1];
        var ok = new Button { Content = "Сохранить", FontSize = 15, Padding = new Thickness(14, 7, 14, 7), Margin = new Thickness(6) };
        var cancel = new Button { Content = "Отмена", FontSize = 15, Padding = new Thickness(14, 7, 14, 7), Margin = new Thickness(6) };
        ok.Click += (_, _) => w.DialogResult = true;
        cancel.Click += (_, _) => w.DialogResult = false;
        buttons.Children.Add(cancel);
        buttons.Children.Add(ok);
        ThemeStyler.Apply(w, _data.Settings.Theme == "Тёмная");
        return w.ShowDialog() == true;
    }
    private void DeleteTask() { if (_tasksGrid.SelectedItem is not TaskItem t) return;
        if (MessageBox.Show($"Удалить задачу «{t.Title}»?", "Удаление", MessageBoxButton.YesNo) == MessageBoxResult.Yes) { _taskManager.DeleteTask(t);
            Save();
            RefreshAll();
    } }
    private void SetTaskStatus(string status) { if (_tasksGrid.SelectedItem is not TaskItem t) return;
        _taskManager.ChangeTaskStatus(t, status);
        Save();
        RefreshAll();
    }
    private void DeleteEvent() { if (_eventsGrid.SelectedItem is CalendarEvent e && MessageBox.Show($"Удалить событие «{e.Title}»?", "Удаление", MessageBoxButton.YesNo) == MessageBoxResult.Yes) { _taskManager.DeleteEvent(e);
            Save();
            RefreshAll();
    } }
    private void EditCategory(Category? c) { var name = Field("Название", c?.Name ?? "");
        var color = Field("Цвет HEX", c?.Color ?? "#6366F1");
        if (!ShowDialog("Категория", DialogPanel(("Название", name), ("Цвет", color)))) return;
        if (string.IsNullOrWhiteSpace(name.Text) || !System.Text.RegularExpressions.Regex.IsMatch(color.Text, @"^#[0-9A-Fa-f]{6}$")) { MessageBox.Show("Введите название и цвет в формате #RRGGBB.");
            return;
        } if (c == null) { c = new Category { Id = NextCategoryId() };
            _data.Categories.Add(c);
        } c.Name = name.Text.Trim();
        c.Color = color.Text;
        Save();
        RefreshAll();
    }
    private void DeleteCategory() { if (_categoriesGrid.SelectedItem is not Category c) return;
        if (MessageBox.Show($"Удалить категорию «{c.Name}»? Связи с задачами и событиями будут сброшены.", "Удаление", MessageBoxButton.YesNo) == MessageBoxResult.Yes) { _taskManager.DeleteCategory(c);
            Save();
            RefreshAll();
    } }
    private void CheckReminders()
    {
        var now = DateTime.Now;
        bool added = false;
        foreach (var t in _data.Tasks.Where(t => t.ReminderAt.HasValue && t.ReminderAt.Value <= now && !t.IsCompleted)) { _data.Notifications.Add(new NotificationItem { Id = _data.Notifications.Count == 0 ? 1 : _data.Notifications.Max(n => n.Id) + 1, Title = "Напоминание о задаче", Message = t.Title });
            t.ReminderAt = null;
            added = true;
        }
        foreach (var e in _data.Events.Where(e => e.ReminderAt.HasValue && e.ReminderAt.Value <= now)) { _data.Notifications.Add(new NotificationItem { Id = _data.Notifications.Count == 0 ? 1 : _data.Notifications.Max(n => n.Id) + 1, Title = "Напоминание о событии", Message = e.Title });
            e.ReminderAt = null;
            added = true;
        }
        if (added) { Save();
            RefreshReminders();
            RefreshDashboard();
            if (IsVisible) MessageBox.Show("Появились новые напоминания. Откройте раздел «Напоминания».", "TaskFlow", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
    private sealed class CalendarRow { public int Id { get;
            set;
        } public string Тип { get;
            set;
        } = "";
        public string Название { get;
            set;
        } = "";
        public DateTime Начало { get;
            set;
        } public DateTime Окончание { get;
            set;
        } public string Статус { get;
            set;
        } = "";
        public string Цвет { get;
            set;
        } = "";
    }
}
