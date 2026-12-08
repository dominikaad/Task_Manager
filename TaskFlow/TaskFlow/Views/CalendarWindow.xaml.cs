using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using TaskFlow.Models;
using TaskFlow.Services;

namespace TaskFlow.Views;

public partial class CalendarWindow : UserControl
{
    private readonly AppData _data;
    private readonly Action _save;
    private readonly Action _refresh;
    public ObservableCollection<CalendarEntry> SelectedTasks { get;
    } = new();
    private DateTime CurrentMonth;
    private DateTime SelectedDate;
    private string _calendarMode = "Месяц";
    private bool _isDark;

    public CalendarWindow(AppData data, Action save, Action refresh)
    {
        InitializeComponent();
        _data = data;
        _save = save;
        _refresh = refresh;
        DataContext = this;
        CurrentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        SelectedDate = DateTime.Today;
        DateNavigationPicker.SelectedDate = SelectedDate;
        BuildCalendar();
        UpdateSelectedTasks();
    }

    public void RefreshView()
    {
        BuildCalendar();
        UpdateSelectedTasks();
    }

    public void ApplyTheme(bool dark)
    {
        _isDark = dark;
        var background = dark ? ThemeStyler.DarkBackground : Color.FromRgb(248, 250, 252);
        Background = new SolidColorBrush(background);
        CalendarRoot.Background = new SolidColorBrush(background);
        Resources["CalendarItemBackground"] = new SolidColorBrush(dark ? ThemeStyler.DarkInput : Color.FromRgb(248,250,252));
        Resources["CalendarItemForeground"] = new SolidColorBrush(dark ? ThemeStyler.DarkText : Color.FromRgb(51,65,85));
        Resources["CalendarItemMutedForeground"] = new SolidColorBrush(dark ? ThemeStyler.DarkMuted : Color.FromRgb(100,116,139));
        ThemeStyler.Apply(this, dark);
        BuildCalendar();
        UpdateSelectedTasks();
    }

    private void BuildCalendar()
    {
        CalendarGrid.Children.Clear();
        var culture = new CultureInfo("ru-RU");
        DateTime startDate;
        int cellCount;
        if (_calendarMode == "Месяц")
        {
            startDate = new DateTime(CurrentMonth.Year, CurrentMonth.Month, 1);
            int monthOffset = ((int)startDate.DayOfWeek + 6) % 7;
            int daysInMonth = DateTime.DaysInMonth(CurrentMonth.Year, CurrentMonth.Month);
            int usedCells = monthOffset + daysInMonth;
            int monthRows = (usedCells + 6) / 7;

            // Показываем только недели, в которых есть дни выбранного месяца.
            // Дни соседних месяцев не выводятся: свободные ячейки остаются пустыми.
            startDate = startDate.AddDays(-monthOffset);
            cellCount = monthRows * 7;
            CalendarGrid.Columns = 7;
            CalendarGrid.Rows = monthRows;
            WeekdayHeader.Visibility = Visibility.Visible;
            MonthTitle.Text = culture.TextInfo.ToTitleCase(CurrentMonth.ToString("MMMM yyyy", culture));
        }
        else if (_calendarMode == "Неделя")
        {
            startDate = SelectedDate.Date.AddDays(-((int)SelectedDate.DayOfWeek + 6) % 7);
            cellCount = 7;
            CalendarGrid.Columns = 7;
            CalendarGrid.Rows = 1;
            WeekdayHeader.Visibility = Visibility.Visible;
            MonthTitle.Text = $"{startDate:dd.MM.yyyy} — {startDate.AddDays(6):dd.MM.yyyy}";
        }
        else if (_calendarMode == "День")
        {
            startDate = SelectedDate.Date;
            cellCount = 1;
            CalendarGrid.Columns = 1;
            CalendarGrid.Rows = 1;
            WeekdayHeader.Visibility = Visibility.Collapsed;
            MonthTitle.Text = culture.TextInfo.ToTitleCase(SelectedDate.ToString("dd MMMM yyyy", culture));
        }
        else
        {
            startDate = SelectedDate.Date;
            cellCount = 30;
            CalendarGrid.Columns = 1;
            CalendarGrid.Rows = 30;
            WeekdayHeader.Visibility = Visibility.Collapsed;
            MonthTitle.Text = $"Предстоящие 30 дней · {SelectedDate:dd.MM.yyyy}";
        }

        for (int i = 0; i < cellCount; i++)
        {
            DateTime date = startDate.AddDays(i);

            if (_calendarMode == "Месяц" &&
            (date.Month != CurrentMonth.Month || date.Year != CurrentMonth.Year))
            {
                CalendarGrid.Children.Add(new Border
                {
                    Margin = new Thickness(3),
                    Background = Brushes.Transparent,
                    IsHitTestVisible = false
                });
                continue;
            }

            var tasks = _data.Tasks.Where(t => TaskMatchesDate(t, date)).ToList();
            var events = _data.Events.Where(e => e.StartDateTime.Date <= date.Date && e.EndDateTime.Date >= date.Date).ToList();
            bool today = date.Date == DateTime.Today;
            bool selected = date.Date == SelectedDate.Date;
            var button = new Button
            {
                Margin = new Thickness(3), Padding = new Thickness(3), MinHeight = _calendarMode == "Список" ? 42 : 70,
                Tag = date, Cursor = Cursors.Hand, BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(_isDark ? ThemeStyler.DarkBorder : Color.FromRgb(226,232,240)),
                Background = new SolidColorBrush(_isDark ? ThemeStyler.DarkSurface : Colors.White),
                HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch
            };
            bool isWeekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            if (_calendarMode == "Месяц" && isWeekend)
            button.Background = new SolidColorBrush(_isDark ? Color.FromRgb(74, 43, 55) : Color.FromRgb(255,247,247));
            if (today) { button.Background = new SolidColorBrush(_isDark ? Color.FromRgb(35, 67, 100) : Color.FromRgb(239,246,255));
                button.BorderBrush = new SolidColorBrush(_isDark ? Color.FromRgb(59,130,246) : Color.FromRgb(147,197,253));
            }
            if (selected) { button.Background = new SolidColorBrush(_isDark ? Color.FromRgb(67, 56, 120) : Color.FromRgb(245,243,255));
                button.BorderBrush = new SolidColorBrush(_isDark ? Color.FromRgb(139,92,246) : Color.FromRgb(196,181,253));
            }

            var content = new StackPanel { Orientation = _calendarMode == "Список" ? Orientation.Horizontal : Orientation.Vertical, HorizontalAlignment = HorizontalAlignment.Stretch };
            var dayNumber = new TextBlock
            {
                Text = date.ToString(_calendarMode == "Список" ? "ddd, dd.MM.yyyy" : "d", culture),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = _calendarMode == "Список" ? HorizontalAlignment.Left : HorizontalAlignment.Center,
                Width = _calendarMode == "Список" ? 125 : double.NaN,
                Foreground = isWeekend ? new SolidColorBrush(Color.FromRgb(220,90,100)) : new SolidColorBrush(_isDark ? ThemeStyler.DarkText : Color.FromRgb(30,41,59))
            };
            if (selected) dayNumber.Foreground = new SolidColorBrush(_isDark ? Color.FromRgb(221,214,254) : Color.FromRgb(55,48,163));
            else if (today) dayNumber.Foreground = new SolidColorBrush(_isDark ? Color.FromRgb(147,197,253) : Color.FromRgb(37,99,235));
            content.Children.Add(dayNumber);
            if (tasks.Count + events.Count > 0)
            {
                content.Children.Add(new TextBlock { Text = $"Задач: {tasks.Count} · Событий: {events.Count}", FontSize = 10, Foreground = new SolidColorBrush(_isDark ? ThemeStyler.DarkMuted : Color.FromRgb(71,85,105)), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(2) });
                int maxItems = _calendarMode == "Список" ? 3 : 2;
                foreach (var t in tasks.Take(maxItems)) content.Children.Add(new TextBlock { Text = "• " + t.Title, FontSize = 9, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = t.Title, Foreground = t.IsOverdue ? Brushes.IndianRed : GetTaskBrush(t), Margin = new Thickness(5,0,0,0) });
                foreach (var ev in events.Take(Math.Max(0, maxItems - tasks.Take(maxItems).Count()))) content.Children.Add(new TextBlock { Text = "◆ " + ev.StartDateTime.ToString("HH:mm") + " " + ev.Title, FontSize = 9, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = ev.Title, Foreground = ParseBrush(_data.Categories.FirstOrDefault(c => c.Id == ev.CategoryId)?.Color ?? ev.Color), Margin = new Thickness(5,0,0,0) });
            }
            button.Content = content;
            button.Click += CalendarDay_Click;
            CalendarGrid.Children.Add(button);
        }
    }

    private Brush GetTaskBrush(TaskItem task)
    {
        var categoryColor = _data.Categories.FirstOrDefault(c => c.Id == task.CategoryId)?.Color;
        if (!string.IsNullOrWhiteSpace(categoryColor)) return ParseBrush(categoryColor);
        return task.Priority switch { "Критический" => Brushes.IndianRed, "Высокий" => Brushes.DarkOrange, "Средний" => Brushes.RoyalBlue, _ => Brushes.SeaGreen };
    }

    private static Brush ParseBrush(string? value)
    {
        try { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(value ?? "#0EA5E9"));
        }
        catch { return Brushes.SteelBlue;
        }
    }

    private static bool TaskMatchesDate(TaskItem task, DateTime date) =>
    (task.StartDate.HasValue && task.StartDate.Value.Date == date.Date) ||
    (task.Deadline.HasValue && task.Deadline.Value.Date == date.Date);

    private void UpdateSelectedTasks()
    {
        SelectedTasks.Clear();
        var tasks = _data.Tasks.Where(t => TaskMatchesDate(t, SelectedDate))
        .Where(t => ShowCompletedCheckBox.IsChecked == true || !t.IsCompleted)
        .Select(t => new CalendarEntry(t, null, () => { _save(); _refresh(); BuildCalendar(); }));
        var events = _data.Events.Where(e => e.StartDateTime.Date <= SelectedDate.Date && e.EndDateTime.Date >= SelectedDate.Date)
        .Select(e => new CalendarEntry(null, e, () => { _save(); _refresh(); BuildCalendar(); }));
        foreach (var entry in tasks.Concat(events).OrderBy(x => x.SortTime)) SelectedTasks.Add(entry);
        SelectedDateText.Text = $"Задачи и события на {SelectedDate:dd.MM.yyyy}";
    }

    private void CalendarDay_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: DateTime date })
        {
            SelectedDate = date;
            DateNavigationPicker.SelectedDate = date;
            if (_calendarMode == "Месяц") CurrentMonth = new DateTime(date.Year, date.Month, 1);
            BuildCalendar();
            UpdateSelectedTasks();
        }
    }

    private void SetMode(string mode)
    {
        _calendarMode = mode;
        var inactiveBackground = _isDark ? new SolidColorBrush(ThemeStyler.DarkInput) : Brushes.White;
        var inactiveForeground = new SolidColorBrush(_isDark ? ThemeStyler.DarkText : Color.FromRgb(51,65,85));
        MonthModeButton.Background = mode == "Месяц" ? new SolidColorBrush(Color.FromRgb(79,70,229)) : inactiveBackground;
        MonthModeButton.Foreground = mode == "Месяц" ? Brushes.White : inactiveForeground;
        WeekModeButton.Background = mode == "Неделя" ? new SolidColorBrush(Color.FromRgb(79,70,229)) : inactiveBackground;
        WeekModeButton.Foreground = mode == "Неделя" ? Brushes.White : inactiveForeground;
        DayModeButton.Background = mode == "День" ? new SolidColorBrush(Color.FromRgb(79,70,229)) : inactiveBackground;
        DayModeButton.Foreground = mode == "День" ? Brushes.White : inactiveForeground;
        ListModeButton.Background = mode == "Список" ? new SolidColorBrush(Color.FromRgb(79,70,229)) : inactiveBackground;
        ListModeButton.Foreground = mode == "Список" ? Brushes.White : inactiveForeground;
        BuildCalendar();
        UpdateSelectedTasks();
    }

    private void PreviousMonth_Click(object sender, RoutedEventArgs e)
    {
        if (_calendarMode == "Месяц") { CurrentMonth = CurrentMonth.AddMonths(-1);
            SelectedDate = new DateTime(CurrentMonth.Year, CurrentMonth.Month, Math.Min(SelectedDate.Day, DateTime.DaysInMonth(CurrentMonth.Year, CurrentMonth.Month)));
        }
        else if (_calendarMode == "Неделя") SelectedDate = SelectedDate.AddDays(-7);
        else if (_calendarMode == "День") SelectedDate = SelectedDate.AddDays(-1);
        else SelectedDate = SelectedDate.AddDays(-30);
        DateNavigationPicker.SelectedDate = SelectedDate;
        BuildCalendar();
        UpdateSelectedTasks();
    }
    private void NextMonth_Click(object sender, RoutedEventArgs e)
    {
        if (_calendarMode == "Месяц") { CurrentMonth = CurrentMonth.AddMonths(1);
            SelectedDate = new DateTime(CurrentMonth.Year, CurrentMonth.Month, Math.Min(SelectedDate.Day, DateTime.DaysInMonth(CurrentMonth.Year, CurrentMonth.Month)));
        }
        else if (_calendarMode == "Неделя") SelectedDate = SelectedDate.AddDays(7);
        else if (_calendarMode == "День") SelectedDate = SelectedDate.AddDays(1);
        else SelectedDate = SelectedDate.AddDays(30);
        DateNavigationPicker.SelectedDate = SelectedDate;
        BuildCalendar();
        UpdateSelectedTasks();
    }
    private void Today_Click(object sender, RoutedEventArgs e) { SelectedDate = DateTime.Today;
        CurrentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        DateNavigationPicker.SelectedDate = SelectedDate;
        BuildCalendar();
        UpdateSelectedTasks();
    }
    private void DateNavigationPicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
    { if (DateNavigationPicker.SelectedDate is DateTime d) { SelectedDate = d;
            CurrentMonth = new DateTime(d.Year,d.Month,1);
            BuildCalendar();
            UpdateSelectedTasks();
    } }
    private void MonthMode_Click(object sender, RoutedEventArgs e) => SetMode("Месяц");
    private void WeekMode_Click(object sender, RoutedEventArgs e) => SetMode("Неделя");
    private void DayMode_Click(object sender, RoutedEventArgs e) => SetMode("День");
    private void ListMode_Click(object sender, RoutedEventArgs e) => SetMode("Список");
    private void CompletedFilter_Click(object sender, RoutedEventArgs e) => UpdateSelectedTasks();
    private void AddTask_Click(object sender, RoutedEventArgs e) => EditTask(null);
    private void AddEvent_Click(object sender, RoutedEventArgs e) => EditEvent(null);
    private void DeleteSelected_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedTasksList.SelectedItem is not CalendarEntry entry) return;
        string name = entry.Title;
        if (MessageBox.Show($"Удалить «{name}»?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        if (entry.Task != null) _data.Tasks.Remove(entry.Task);
        if (entry.Event != null) _data.Events.Remove(entry.Event);
        _save();
        _refresh();
        BuildCalendar();
        UpdateSelectedTasks();
    }
    private void MoveSelected_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedTasksList.SelectedItem is not CalendarEntry entry) { MessageBox.Show("Сначала выберите задачу или событие в списке.");
            return;
        }
        if (entry.Task != null)
        {
            var task = entry.Task;
            var oldDate = (task.StartDate ?? task.Deadline ?? SelectedDate).Date;
            var shift = SelectedDate.Date - oldDate;
            if (task.StartDate.HasValue) task.StartDate = task.StartDate.Value.AddDays(shift.TotalDays);
            if (task.Deadline.HasValue) task.Deadline = task.Deadline.Value.AddDays(shift.TotalDays);
            if (!task.StartDate.HasValue && !task.Deadline.HasValue) task.Deadline = SelectedDate;
        }
        if (entry.Event != null)
        {
            var duration = entry.Event.EndDateTime - entry.Event.StartDateTime;
            entry.Event.StartDateTime = SelectedDate.Date + entry.Event.StartDateTime.TimeOfDay;
            entry.Event.EndDateTime = entry.Event.StartDateTime + duration;
        }
        _save();
        _refresh();
        BuildCalendar();
        UpdateSelectedTasks();
    }

    private void SelectedTasksList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is ListBox list && list.SelectedItem is CalendarEntry item)
        {
            if (item.Task != null) EditTask(item.Task);
            else if (item.Event != null) EditEvent(item.Event);
        }
    }

    private void EditTask(TaskItem? task)
    {
        bool creating = task == null;
        task ??= new TaskItem { Id = _data.Tasks.Count == 0 ? 1 : _data.Tasks.Max(x => x.Id) + 1, Deadline = SelectedDate };
        var title = Input("Название", task.Title);
        var description = Input("Описание", task.Description);
        var deadline = new DatePicker { SelectedDate = task.Deadline ?? SelectedDate, Margin = new Thickness(5) };
        var startDate = new DatePicker { SelectedDate = task.StartDate, Margin = new Thickness(5) };
        var priority = new ComboBox { ItemsSource = new[] { "Низкий", "Средний", "Высокий", "Критический" }, SelectedItem = task.Priority, Margin = new Thickness(5) };
        var status = new ComboBox { ItemsSource = new[] { "Новая", "В процессе", "Выполнена", "Отменена" }, SelectedItem = task.Status, Margin = new Thickness(5) };
        var category = new ComboBox { ItemsSource = _data.Categories, DisplayMemberPath = "Name", SelectedItem = _data.Categories.FirstOrDefault(c => c.Id == task.CategoryId), Margin = new Thickness(5) };
        var reminder = new ReminderPicker(task.ReminderAt, task.Deadline ?? SelectedDate);
        var panel = DialogPanel(("Название", title), ("Описание", description), ("Дата начала", startDate), ("Срок выполнения", deadline), ("Приоритет", priority), ("Статус", status), ("Категория", category), ("", reminder));
        if (ShowEditor("Задача", panel))
        {
            if (string.IsNullOrWhiteSpace(title.Text)) { MessageBox.Show("Введите название задачи.");
                return;
            }
            if (!reminder.TryGetValue(out var reminderAt, out var reminderError)) { MessageBox.Show(reminderError, "Некорректное напоминание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!reminderAt.HasValue && deadline.SelectedDate.HasValue && _data.Settings.DefaultReminderMinutes > 0)
            reminderAt = deadline.SelectedDate.Value.Date.AddHours(9).AddMinutes(-_data.Settings.DefaultReminderMinutes);
            task.Title = title.Text.Trim();
            task.Description = description.Text;
            task.StartDate = startDate.SelectedDate;
            task.Deadline = deadline.SelectedDate;
            task.Priority = priority.SelectedItem?.ToString() ?? "Средний";
            task.Status = status.SelectedItem?.ToString() ?? "Новая";
            task.CategoryId = (category.SelectedItem as Category)?.Id;
            task.ReminderAt = reminderAt;
            if (creating) _data.Tasks.Add(task);
            _save();
            _refresh();
            BuildCalendar();
            UpdateSelectedTasks();
        }
    }

    private void EditEvent(CalendarEvent? ev)
    {
        bool creating = ev == null;
        ev ??= new CalendarEvent { Id = _data.Events.Count == 0 ? 1 : _data.Events.Max(x => x.Id) + 1, StartDateTime = SelectedDate.Date.AddHours(9), EndDateTime = SelectedDate.Date.AddHours(10) };
        var title = Input("Название", ev.Title);
        var description = Input("Описание", ev.Description);
        var date = new DatePicker { SelectedDate = ev.StartDateTime.Date, Margin = new Thickness(5) };
        var begin = Input("Время начала (ЧЧ:ММ)", ev.StartDateTime.ToString("HH:mm"));
        var end = Input("Время окончания (ЧЧ:ММ)", ev.EndDateTime.ToString("HH:mm"));
        var location = Input("Место проведения", ev.Location);
        var color = Input("Цвет (#RRGGBB)", ev.Color);
        var category = new ComboBox { ItemsSource = _data.Categories, DisplayMemberPath = "Name", SelectedItem = _data.Categories.FirstOrDefault(c => c.Id == ev.CategoryId), Margin = new Thickness(5) };
        var reminder = new ReminderPicker(ev.ReminderAt, ev.StartDateTime.Date);
        var panel = DialogPanel(("Название", title), ("Описание", description), ("Дата", date), ("Начало", begin), ("Окончание", end), ("Место", location), ("Категория", category), ("Цвет", color), ("", reminder));
        if (ShowEditor("Событие", panel))
        {
            if (string.IsNullOrWhiteSpace(title.Text) || date.SelectedDate == null || !TimeSpan.TryParse(begin.Text, out var b) || !TimeSpan.TryParse(end.Text, out var en) || en <= b)
            { MessageBox.Show("Проверьте название, дату и время: окончание должно быть позже начала.");
                return;
            }
            if (!reminder.TryGetValue(out var reminderAt, out var reminderError)) { MessageBox.Show(reminderError, "Некорректное напоминание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!reminderAt.HasValue && _data.Settings.DefaultReminderMinutes > 0)
            reminderAt = (date.SelectedDate.Value.Date + b).AddMinutes(-_data.Settings.DefaultReminderMinutes);
            if (!System.Text.RegularExpressions.Regex.IsMatch(color.Text, "^#[0-9A-Fa-f]{6}$")) { MessageBox.Show("Цвет должен быть в формате #RRGGBB.");
                return;
            }
            ev.Title = title.Text.Trim();
            ev.Description = description.Text;
            ev.StartDateTime = date.SelectedDate.Value.Date + b;
            ev.EndDateTime = date.SelectedDate.Value.Date + en;
            ev.Location = location.Text;
            ev.Color = color.Text;
            ev.CategoryId = (category.SelectedItem as Category)?.Id;
            ev.ReminderAt = reminderAt;
            if (creating) _data.Events.Add(ev);
            _save();
            _refresh();
            BuildCalendar();
            UpdateSelectedTasks();
        }
    }

    private static TextBox Input(string label, string value) => new() { Text = value, MinWidth = 230, Margin = new Thickness(5), ToolTip = label };
    private static StackPanel DialogPanel(params (string Label, FrameworkElement Control)[] fields)
    { var p = new StackPanel { Margin = new Thickness(10) };
        foreach (var f in fields) { p.Children.Add(new TextBlock { Text = f.Label, Margin = new Thickness(5,5,5,0), Foreground = new SolidColorBrush(Color.FromRgb(71,85,105)) });
            p.Children.Add(f.Control);
        } return p;
    }
    private bool ShowEditor(string title, UIElement content)
    { var w = new Window { Title = title, Owner = Window.GetWindow(this), WindowStartupLocation = WindowStartupLocation.CenterOwner, SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize, Content = new DockPanel { LastChildFill = true, Children = { content } } };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(10) };
        var ok = new Button { Content = "Сохранить", IsDefault = true, Padding = new Thickness(14,7,14,7), Margin = new Thickness(4) };
        var cancel = new Button { Content = "Отмена", IsCancel = true, Padding = new Thickness(14,7,14,7), Margin = new Thickness(4) };
        ok.Click += (_,_) => w.DialogResult = true;
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);
        DockPanel.SetDock(buttons,Dock.Bottom);
        ((DockPanel)w.Content).Children.Add(buttons);
        ThemeStyler.Apply(w, _isDark);
        return w.ShowDialog() == true;
    }

    public sealed class CalendarEntry
    {
        public TaskItem? Task { get;
        } public CalendarEvent? Event { get;
        }
        private readonly Action _changed;
        public CalendarEntry(TaskItem? task, CalendarEvent? ev, Action changed) { Task = task;
            Event = ev;
            _changed = changed;
        }
        public bool IsTask => Task != null;
        public bool IsCompleted { get => Task?.IsCompleted ?? false;
            set { if (Task != null && Task.IsCompleted != value) { Task.IsCompleted = value;
                    _changed();
        } } }
        public string Title => Task?.Title ?? Event?.Title ?? "";
        public string Detail => Task != null ? (Task.DeadlineStatusText + " · " + Task.Description) : $"{Event!.StartDateTime:HH:mm}–{Event.EndDateTime:HH:mm} · {Event.Location}";
        public string Badge => Task?.Priority ?? "Событие";
        public DateTime SortTime => Task?.StartDate ?? Task?.Deadline ?? Event?.StartDateTime ?? DateTime.MaxValue;
    }
}
