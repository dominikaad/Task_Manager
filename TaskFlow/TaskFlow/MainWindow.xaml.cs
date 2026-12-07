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
    private readonly AppData _data;
    private readonly AuthenticatedUser _currentUser;
    private readonly ContentControl _pageHost = new();
    private readonly Dictionary<string, UIElement> _pages = new();
    private StackPanel? _taskCardsPanel;
    private TextBox _newTaskTitle = new() { MinWidth = 220, Height = 38, FontSize = 15, Margin = new Thickness(4) };
    private ComboBox _newTaskPriority = Combo(new[] { "Низкий", "Средний", "Высокий", "Критический" });
    private DatePicker _newTaskDeadline = new() { Width = 160, FontSize = 15, Margin = new Thickness(4) };
    private TextBlock _totalTasksText = new();
    private TextBlock _activeTasksText = new();
    private TextBlock _completedTasksText = new();
    private TextBlock _overdueTasksText = new();
    private readonly DataGrid _tasksGrid = GridView();
    private readonly DataGrid _eventsGrid = GridView();
    private readonly DataGrid _calendarGrid = GridView();
    private readonly DataGrid _remindersGrid = GridView();
    private readonly TextBox _search = new() { Width = 220, FontSize = 15, Margin = new Thickness(4) };
    private readonly ComboBox _statusFilter = Combo(new[] { "Все статусы", "Новая", "В процессе", "Выполнена", "Отменена" });
    private readonly ComboBox _priorityFilter = Combo(new[] { "Все приоритеты", "Низкий", "Средний", "Высокий", "Критический" });
    private readonly ComboBox _categoryFilter = new() { MinWidth = 150, FontSize = 15, Margin = new Thickness(4), Padding = new Thickness(5) };
    private readonly ComboBox _dateFilter = Combo(new[] { "Все сроки", "Просроченные", "Сегодня", "На этой неделе", "Без срока" });
    private readonly ComboBox _sort = Combo(new[] { "По дате создания", "По сроку", "По приоритету", "По статусу" });
    private readonly DatePicker _calendarDate = new() { SelectedDate = DateTime.Today, Width = 150, FontSize = 15, Margin = new Thickness(5) };
    private readonly Calendar _monthCalendar = new() { SelectionMode = CalendarSelectionMode.SingleDate, DisplayDate = DateTime.Today, SelectedDate = DateTime.Today, Margin = new Thickness(5), MaxWidth = 360 };
    private string _calendarMode = "Список";
    private readonly TextBlock _dashboardGreeting = new() { FontSize = 30, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 8) };
    private readonly TextBlock _dashboardDate = new() { FontSize = 16, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 8) };
    private readonly StackPanel _todayTasksPanel = new() { Margin = new Thickness(0, 8, 0, 0) };
    private readonly StackPanel _todayEventsPanel = new() { Margin = new Thickness(0, 8, 0, 0) };
    private readonly TextBlock _statistics = new() { FontSize = 18, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(12) };
    private readonly TextBox _userName = new() { Width = 250, FontSize = 15 };
    private readonly TextBox _reminderMinutes = new() { Width = 120, FontSize = 15 };
    private readonly PasswordBox _currentPassword = new() { Width = 260, FontSize = 15, Margin = new Thickness(4) };
    private readonly PasswordBox _newPassword = new() { Width = 260, FontSize = 15, Margin = new Thickness(4) };
    private readonly PasswordBox _confirmNewPassword = new() { Width = 260, FontSize = 15, Margin = new Thickness(4) };
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(30) };

    public MainWindow(AuthenticatedUser user)
    {
        _currentUser = user;
        InitializeComponent();
        _data = TaskStorageService.Load();
        _data.Settings.UserName = _currentUser.Username;
        Title = $"TaskFlow — {_currentUser.Username}";
        if (_data.Categories.Count == 0) _data.Categories.AddRange(new[] { new Category { Id = 1, Name = "Работа", Color = "#6366F1" }, new Category { Id = 2, Name = "Учёба", Color = "#0EA5E9" }, new Category { Id = 3, Name = "Личное", Color = "#16A34A" }, new Category { Id = 4, Name = "Спорт", Color = "#F97316" }, new Category { Id = 5, Name = "Отдых", Color = "#A855F7" } });
        if (_data.Tasks.Count == 0 && _data.Events.Count == 0) { _data.Tasks.Add(new TaskItem { Id = NextTaskId(), Title = "Познакомиться с TaskFlow", Priority = "Средний", Deadline = DateTime.Today.AddDays(1), CreatedAt = DateTime.Now }); Save(); }
        BuildShell(); RefreshAll();
        _timer.Tick += (_, _) => CheckReminders(); _timer.Start();
        Closing += (_, _) => Save();
    }
    private static DataGrid GridView() => new() { AutoGenerateColumns = true, IsReadOnly = true, CanUserAddRows = false, FontSize = 15, Margin = new Thickness(5), SelectionMode = DataGridSelectionMode.Single };
    private static ComboBox Combo(IEnumerable<string> values) { var c = new ComboBox { ItemsSource = values, SelectedIndex = 0, MinWidth = 150, FontSize = 15, Margin = new Thickness(4), Padding = new Thickness(5) }; return c; }
    private static Button Btn(string text, RoutedEventHandler action) { var b = new Button { Content = text, FontSize = 15, Padding = new Thickness(14, 8, 14, 8), Margin = new Thickness(4), Background = new SolidColorBrush(Color.FromRgb(99, 102, 241)), Foreground = Brushes.White, BorderThickness = new Thickness(0), Cursor = System.Windows.Input.Cursors.Hand }; b.Click += action; return b; }
    private static TextBlock Heading(string text) => new() { Text = text, FontSize = 26, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(30, 41, 59)), Margin = new Thickness(8, 12, 8, 12) };
    private void BuildShell()
    {
        Root.Children.Clear();
        var layout = new Grid();
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(255) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Root.Children.Add(layout);

        var side = new StackPanel { Background = new SolidColorBrush(Color.FromRgb(30, 41, 59)), Margin = new Thickness(0) };
        Grid.SetColumn(side, 0); layout.Children.Add(side);
        side.Children.Add(new TextBlock { Text = "TaskFlow", FontSize = 30, FontWeight = FontWeights.Bold, Foreground = Brushes.White, Margin = new Thickness(22, 25, 10, 30) });
        side.Children.Add(new TextBlock { Text = "ПЛАНИРОВАНИЕ", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)), Margin = new Thickness(18, 0, 0, 12) });

        var names = new[] { "Главная", "Мои задачи", "Календарь", "События", "Категории", "Напоминания", "Статистика", "Настройки" };
        foreach (var name in names)
        {
            var b = new Button { Content = name, Tag = name, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(18, 13, 10, 13), Margin = new Thickness(8, 2, 8, 2), Background = Brushes.Transparent, Foreground = new SolidColorBrush(Color.FromRgb(226, 232, 240)), BorderThickness = new Thickness(0), FontSize = 16, Cursor = System.Windows.Input.Cursors.Hand };
            b.Click += (_, _) => ShowPage((string)b.Tag);
            side.Children.Add(b);
        }
        side.Children.Add(new TextBlock { Text = "Версия 1.0", Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)), FontSize = 13, Margin = new Thickness(18, 30, 0, 8) });

        Grid.SetColumn(_pageHost, 1); layout.Children.Add(_pageHost);
        _pages["Главная"] = WrapPage(BuildDashboard());
        _pages["Мои задачи"] = WrapPage(BuildTasks());
        _pages["Календарь"] = BuildCalendar();
        _pages["События"] = WrapPage(BuildEvents());
        _pages["Категории"] = WrapPage(BuildCategories());
        _pages["Напоминания"] = WrapPage(BuildReminders());
        _pages["Статистика"] = WrapPage(BuildStatistics());
        _pages["Настройки"] = WrapPage(BuildSettings());
        ShowPage("Главная");
    }
    private static UIElement WrapPage(UIElement content) => new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = content };
    private void ShowPage(string name) { if (_pages.TryGetValue(name, out var page)) { _pageHost.Content = page; if (name == "Календарь" && page is CalendarWindow calendar) calendar.RefreshView(); } }
    private StackPanel Page(string title) { var p = new StackPanel { Margin = new Thickness(22) }; p.Children.Add(Heading(title)); return p; }
    private UIElement BuildDashboard()
    {
        var p = new StackPanel { Margin = new Thickness(28, 24, 28, 28) };
        var hero = new Border
        {
            CornerRadius = new CornerRadius(18),
            Padding = new Thickness(28, 26, 28, 26),
            Margin = new Thickness(0, 0, 0, 20),
            Background = Brushes.White
        };

        var heroContent = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        heroContent.Children.Add(new TextBlock
        {
            Text = "TASKFLOW",
            FontSize = 48,
            FontWeight = FontWeights.ExtraBold,
            Foreground = new SolidColorBrush(Color.FromRgb(99, 102, 241)),
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 12)
        });
        heroContent.Children.Add(new TextBlock
        {
            Text = "Приложение для планирования задач и событий. Организуйте свой день, следите за сроками и держите важные дела под контролем.",
            FontSize = 16,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)),
            MaxWidth = 760,
            Margin = new Thickness(0, 0, 0, 22)
        });
        heroContent.Children.Add(_dashboardGreeting);
        heroContent.Children.Add(_dashboardDate);

        hero.Child = heroContent;
        p.Children.Add(hero);

        var columns = new Grid();
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var eventsContent = new StackPanel();
        eventsContent.Children.Add(new TextBlock
        {
            Text = "События на сегодня",
            FontSize = 19,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(30, 41, 59))
        });
        eventsContent.Children.Add(_todayEventsPanel);
        var eventsCard = new Border
        {
            Background = Brushes.White,
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(18),
            Margin = new Thickness(0, 0, 10, 0),
            BorderBrush = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
            BorderThickness = new Thickness(1),
            Child = eventsContent
        };
        Grid.SetColumn(eventsCard, 0);
        columns.Children.Add(eventsCard);

        var tasksContent = new StackPanel();
        tasksContent.Children.Add(new TextBlock
        {
            Text = "Задачи на сегодня",
            FontSize = 19,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(30, 41, 59))
        });
        tasksContent.Children.Add(_todayTasksPanel);
        var tasksCard = new Border
        {
            Background = Brushes.White,
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(18),
            Margin = new Thickness(10, 0, 0, 0),
            BorderBrush = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
            BorderThickness = new Thickness(1),
            Child = tasksContent
        };
        Grid.SetColumn(tasksCard, 1);
        columns.Children.Add(tasksCard);

        p.Children.Add(columns);
        return p;
    }
    private UIElement BuildTasks()
    {
        var p = Page("Мои задачи");
        p.Children.Add(new TextBlock { Text = "Управляйте своими задачами и следите за сроками", FontSize = 15, Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)), Margin = new Thickness(8, 0, 8, 20) });

        var stats = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 20) };
        stats.Children.Add(StatCard("Всего задач", _totalTasksText, "#1E293B"));
        stats.Children.Add(StatCard("Активные", _activeTasksText, "#D97706"));
        stats.Children.Add(StatCard("Выполнено", _completedTasksText, "#16A34A"));
        stats.Children.Add(StatCard("Просрочено", _overdueTasksText, "#EF4444"));
        p.Children.Add(stats);

        var addCard = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(10), Padding = new Thickness(20), Margin = new Thickness(0, 0, 0, 20) };
        var addPanel = new StackPanel();
        addPanel.Children.Add(new TextBlock { Text = "Добавить новую задачу", FontSize = 20, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(30, 41, 59)), Margin = new Thickness(0, 0, 0, 12) });
        var addFields = new WrapPanel();
        var titleBox = new StackPanel { Margin = new Thickness(0, 0, 12, 0) }; titleBox.Children.Add(new TextBlock { Text = "Название задачи", FontSize = 14, Foreground = Brushes.Gray, Margin = new Thickness(4) }); titleBox.Children.Add(_newTaskTitle); addFields.Children.Add(titleBox);
        var priorityBox = new StackPanel { Margin = new Thickness(0, 0, 12, 0) }; priorityBox.Children.Add(new TextBlock { Text = "Приоритет", FontSize = 14, Foreground = Brushes.Gray, Margin = new Thickness(4) }); priorityBox.Children.Add(_newTaskPriority); addFields.Children.Add(priorityBox);
        var deadlineBox = new StackPanel(); deadlineBox.Children.Add(new TextBlock { Text = "Срок выполнения", FontSize = 14, Foreground = Brushes.Gray, Margin = new Thickness(4) }); deadlineBox.Children.Add(_newTaskDeadline); addFields.Children.Add(deadlineBox);
        addPanel.Children.Add(addFields);
        addPanel.Children.Add(Btn("Добавить задачу", (_, _) => AddTaskFromOriginalForm()));
        addCard.Child = addPanel; p.Children.Add(addCard);

        var filterCard = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(10), Padding = new Thickness(20), Margin = new Thickness(0, 0, 0, 18) };
        var filterPanel = new StackPanel(); filterPanel.Children.Add(new TextBlock { Text = "Поиск и фильтрация", FontSize = 20, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(30, 41, 59)), Margin = new Thickness(0, 0, 0, 12) });
        _search.Width = 260; _search.Margin = new Thickness(4, 4, 4, 10); _search.ToolTip = "Введите название или описание задачи"; _search.TextChanged += (_, _) => RefreshTasks(); filterPanel.Children.Add(_search);
        var filters = new WrapPanel();
        AddFilter(filters, "Приоритет", _priorityFilter, 175);
        AddFilter(filters, "Статус", _statusFilter, 155);
        AddFilter(filters, "Категория", _categoryFilter, 170);
        AddFilter(filters, "Срок", _dateFilter, 160);
        AddFilter(filters, "Сортировка", _sort, 220);
        _statusFilter.SelectionChanged += (_, _) => RefreshTasks(); _priorityFilter.SelectionChanged += (_, _) => RefreshTasks(); _categoryFilter.SelectionChanged += (_, _) => RefreshTasks(); _dateFilter.SelectionChanged += (_, _) => RefreshTasks(); _sort.SelectionChanged += (_, _) => RefreshTasks();
        filterPanel.Children.Add(filters); filterCard.Child = filterPanel; p.Children.Add(filterCard);

        p.Children.Add(new TextBlock { Text = "Список задач", FontSize = 22, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(30, 41, 59)), Margin = new Thickness(0, 0, 0, 12) });
        _taskCardsPanel = new StackPanel(); p.Children.Add(_taskCardsPanel);
        return p;
    }
    private static Border StatCard(string label, TextBlock value, string color)
    {
        value.Text = "0"; value.FontSize = 30; value.FontWeight = FontWeights.Bold; value.Foreground = (Brush)new BrushConverter().ConvertFromString(color)!; value.Margin = new Thickness(0, 8, 0, 0);
        var content = new StackPanel(); content.Children.Add(new TextBlock { Text = label, Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)), FontSize = 15 }); content.Children.Add(value);
        return new Border { Background = Brushes.White, CornerRadius = new CornerRadius(10), Padding = new Thickness(18), Margin = new Thickness(0, 0, 10, 0), Child = content };
    }
    private static void AddFilter(Panel panel, string label, ComboBox combo, double width)
    { var box = new StackPanel { Margin = new Thickness(0, 0, 12, 8) }; box.Children.Add(new TextBlock { Text = label, FontSize = 14, Foreground = Brushes.Gray, Margin = new Thickness(4, 0, 4, 4) }); combo.Width = width; box.Children.Add(combo); panel.Children.Add(box); }
    private void AddTaskFromOriginalForm()
    {
        if (string.IsNullOrWhiteSpace(_newTaskTitle.Text)) { MessageBox.Show("Введите название задачи.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        _data.Tasks.Add(new TaskItem { Id = NextTaskId(), Title = _newTaskTitle.Text.Trim(), Priority = _newTaskPriority.SelectedItem?.ToString() ?? "Средний", Deadline = _newTaskDeadline.SelectedDate, Status = "Новая", CreatedAt = DateTime.Now });
        _newTaskTitle.Clear(); _newTaskDeadline.SelectedDate = null; Save(); RefreshAll();
    }
    private UIElement BuildCalendar()
    {
        return new CalendarWindow(_data, Save, RefreshAll);
    }

    private UIElement BuildEvents()
    {
        var p = Page("Календарные события"); var bar = new WrapPanel(); bar.Children.Add(Btn("＋ Создать событие", (_, _) => EditEvent(null))); bar.Children.Add(Btn("Редактировать", (_, _) => { if (_eventsGrid.SelectedItem is CalendarEvent e) EditEvent(e); })); bar.Children.Add(Btn("Удалить", (_, _) => DeleteEvent())); p.Children.Add(bar); p.Children.Add(_eventsGrid); return p;
    }
    private UIElement BuildCategories()
    {
        var p = Page("Категории"); var bar = new WrapPanel(); bar.Children.Add(Btn("＋ Добавить категорию", (_, _) => EditCategory(null))); bar.Children.Add(Btn("Изменить", (_, _) => { if (_categoriesGrid.SelectedItem is Category c) EditCategory(c); })); bar.Children.Add(Btn("Удалить", (_, _) => DeleteCategory())); p.Children.Add(bar); p.Children.Add(_categoriesGrid); return p;
    }
    private readonly DataGrid _categoriesGrid = GridView();
    private UIElement BuildReminders() { var p = Page("Напоминания и уведомления"); var bar = new WrapPanel(); bar.Children.Add(Btn("Отметить прочитанными", (_, _) => { foreach (var n in _data.Notifications) n.IsRead = true; Save(); RefreshAll(); })); bar.Children.Add(Btn("Проверить сейчас", (_, _) => CheckReminders())); p.Children.Add(bar); p.Children.Add(_remindersGrid); return p; }
    private UIElement BuildStatistics() { var p = Page("Статистика продуктивности"); p.Children.Add(_statistics); p.Children.Add(Btn("Обновить статистику", (_, _) => RefreshStatistics())); return p; }
    private UIElement BuildSettings()
    {
        var p = Page("Настройки аккаунта");
        p.Children.Add(new TextBlock { Text = "Изменение имени", FontSize = 21, FontWeight = FontWeights.SemiBold, Margin = new Thickness(6, 12, 6, 6) });
        p.Children.Add(new TextBlock { Text = "Новое имя пользователя", FontSize = 15, Margin = new Thickness(6, 4, 6, 2) });
        _userName.Text = _currentUser.Username;
        p.Children.Add(_userName);
        p.Children.Add(Btn("Сохранить имя", (_, _) => SaveUsername()));

        p.Children.Add(new Separator { Margin = new Thickness(6, 18, 6, 12) });
        p.Children.Add(new TextBlock { Text = "Изменение пароля", FontSize = 21, FontWeight = FontWeights.SemiBold, Margin = new Thickness(6, 4, 6, 6) });
        p.Children.Add(new TextBlock { Text = "Текущий пароль", FontSize = 15, Margin = new Thickness(6, 4, 6, 2) }); p.Children.Add(_currentPassword);
        p.Children.Add(new TextBlock { Text = "Новый пароль (не менее 8 символов)", FontSize = 15, Margin = new Thickness(6, 4, 6, 2) }); p.Children.Add(_newPassword);
        p.Children.Add(new TextBlock { Text = "Повторите новый пароль", FontSize = 15, Margin = new Thickness(6, 4, 6, 2) }); p.Children.Add(_confirmNewPassword);
        p.Children.Add(Btn("Изменить пароль", (_, _) => ChangePassword()));

        p.Children.Add(new Separator { Margin = new Thickness(6, 18, 6, 12) });
        p.Children.Add(new TextBlock { Text = "Напоминания", FontSize = 21, FontWeight = FontWeights.SemiBold, Margin = new Thickness(6, 4, 6, 6) });
        p.Children.Add(new TextBlock { Text = "За сколько минут до срока показывать напоминание (0 — отключить автоматические напоминания)", FontSize = 15, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(6, 4, 6, 2) });
        p.Children.Add(_reminderMinutes);
        p.Children.Add(Btn("Сохранить настройки напоминаний", (_, _) => SaveReminderSettings()));
        return p;
    }

    private void SaveUsername()
    {
        string newName = _userName.Text.Trim();
        if (!AccountStorageService.TryChangeUsername(_currentUser.Id, newName, out var error))
        {
            MessageBox.Show(string.IsNullOrEmpty(error) ? "Не удалось изменить имя пользователя." : error, "Настройки", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        _currentUser.Username = newName;
        _data.Settings.UserName = newName;
        Title = $"TaskFlow — {newName}";
        Save(); RefreshDashboard();
        MessageBox.Show("Имя пользователя изменено.", "Настройки", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ChangePassword()
    {
        if (_newPassword.Password != _confirmNewPassword.Password)
        {
            MessageBox.Show("Новый пароль и подтверждение не совпадают.", "Настройки", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (!AccountStorageService.TryChangePassword(_currentUser.Id, _currentPassword.Password, _newPassword.Password, out var error))
        {
            MessageBox.Show(error, "Изменение пароля", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        _currentPassword.Clear(); _newPassword.Clear(); _confirmNewPassword.Clear();
        MessageBox.Show("Пароль успешно изменён.", "Настройки", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void SaveReminderSettings()
    {
        if (!int.TryParse(_reminderMinutes.Text, out int minutes) || minutes < 0 || minutes > 10080)
        {
            MessageBox.Show("Укажите число от 0 до 10080 минут.", "Настройки напоминаний", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        _data.Settings.DefaultReminderMinutes = minutes;
        Save();
        MessageBox.Show("Настройки напоминаний сохранены.", "Настройки", MessageBoxButton.OK, MessageBoxImage.Information);
    }
    private int NextTaskId() => _data.Tasks.Count == 0 ? 1 : _data.Tasks.Max(x => x.Id) + 1;
    private int NextEventId() => _data.Events.Count == 0 ? 1 : _data.Events.Max(x => x.Id) + 1;
    private int NextCategoryId() => _data.Categories.Count == 0 ? 1 : _data.Categories.Max(x => x.Id) + 1;
    private void Save() { try { TaskStorageService.Save(_data); } catch (Exception ex) { MessageBox.Show("Не удалось сохранить данные: " + ex.Message, "TaskFlow", MessageBoxButton.OK, MessageBoxImage.Error); } }
    private string CategoryName(int? id) => _data.Categories.FirstOrDefault(c => c.Id == id)?.Name ?? "Без категории";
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
        var s = _search.Text.Trim(); if (s.Length > 0) q = q.Where(t => t.Title.Contains(s, StringComparison.OrdinalIgnoreCase) || t.Description.Contains(s, StringComparison.OrdinalIgnoreCase));
        var st = _statusFilter.SelectedItem?.ToString(); if (!string.IsNullOrEmpty(st) && st != "Все статусы") q = q.Where(t => t.Status == st);
        var pr = _priorityFilter.SelectedItem?.ToString(); if (!string.IsNullOrEmpty(pr) && pr != "Все приоритеты") q = q.Where(t => t.Priority == pr);
        var category = _categoryFilter.SelectedItem?.ToString(); if (!string.IsNullOrEmpty(category) && category != "Все категории") q = q.Where(t => CategoryName(t.CategoryId) == category);
        var dateMode = _dateFilter.SelectedItem?.ToString(); if (dateMode == "Просроченные") q = q.Where(t => t.IsOverdue); else if (dateMode == "Сегодня") q = q.Where(t => t.Deadline?.Date == DateTime.Today); else if (dateMode == "На этой неделе") q = q.Where(t => t.Deadline.HasValue && t.Deadline.Value.Date >= DateTime.Today && t.Deadline.Value.Date < DateTime.Today.AddDays(7)); else if (dateMode == "Без срока") q = q.Where(t => !t.Deadline.HasValue);
        q = (_sort.SelectedIndex) switch { 1 => q.OrderBy(t => t.Deadline ?? DateTime.MaxValue), 2 => q.OrderByDescending(t => PriorityRank(t.Priority)), 3 => q.OrderBy(t => t.Status), _ => q.OrderByDescending(t => t.CreatedAt) };
        var visibleTasks = q.ToList();
        _tasksGrid.ItemsSource = visibleTasks;
        if (_taskCardsPanel != null)
        {
            _taskCardsPanel.Children.Clear();
            foreach (var task in visibleTasks)
            {
                var cardGrid = new Grid(); cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) }); cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var doneBox = new CheckBox { IsChecked = task.IsCompleted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4) };
                doneBox.Checked += (_, _) => { task.Status = "Выполнена"; Save(); RefreshAll(); }; doneBox.Unchecked += (_, _) => { if (task.Status == "Выполнена") task.Status = "Новая"; Save(); RefreshAll(); }; Grid.SetColumn(doneBox, 0); cardGrid.Children.Add(doneBox);
                var details = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                details.Children.Add(new TextBlock { Text = task.Title, FontSize = 17, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(30, 41, 59)), TextDecorations = task.IsCompleted ? TextDecorations.Strikethrough : null });
                details.Children.Add(new TextBlock { Text = $"{task.Priority} · {task.Status} · {CategoryName(task.CategoryId)} · Срок: {(task.Deadline.HasValue ? task.Deadline.Value.ToString("dd.MM.yyyy") : "не задан")}", FontSize = 14, Foreground = task.IsOverdue ? Brushes.IndianRed : new SolidColorBrush(Color.FromRgb(100, 116, 139)), Margin = new Thickness(0, 4, 0, 0) });
                if (!string.IsNullOrWhiteSpace(task.Description)) details.Children.Add(new TextBlock { Text = task.Description, FontSize = 14, Foreground = Brushes.Gray, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
                Grid.SetColumn(details, 1); cardGrid.Children.Add(details);
                var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; actions.Children.Add(Btn("Изменить", (_, _) => EditTask(task))); actions.Children.Add(Btn("Удалить", (_, _) => { if (MessageBox.Show($"Удалить задачу «{task.Title}»?", "Удаление", MessageBoxButton.YesNo) == MessageBoxResult.Yes) { _data.Tasks.Remove(task); Save(); RefreshAll(); } })); Grid.SetColumn(actions, 2); cardGrid.Children.Add(actions);
                _taskCardsPanel.Children.Add(new Border { Background = Brushes.White, CornerRadius = new CornerRadius(10), Padding = new Thickness(15), Margin = new Thickness(0, 0, 0, 10), Child = cardGrid });
            }
            if (visibleTasks.Count == 0) _taskCardsPanel.Children.Add(new TextBlock { Text = "Задачи не найдены. Измените параметры поиска или добавьте новую задачу.", FontSize = 15, Foreground = Brushes.Gray, Margin = new Thickness(8, 15, 8, 15), TextWrapping = TextWrapping.Wrap });
        }
        _totalTasksText.Text = _data.Tasks.Count.ToString(); _activeTasksText.Text = _data.Tasks.Count(t => !t.IsCompleted && t.Status != "Отменена").ToString(); _completedTasksText.Text = _data.Tasks.Count(t => t.IsCompleted).ToString(); _overdueTasksText.Text = _data.Tasks.Count(t => t.IsOverdue).ToString();
        _tasksGrid.Columns.Clear(); _tasksGrid.AutoGenerateColumns = false;
        AddCol(_tasksGrid, "Название", "Title"); AddCol(_tasksGrid, "Описание", "Description"); AddCol(_tasksGrid, "Категория", "CategoryId"); AddCol(_tasksGrid, "Приоритет", "Priority"); AddCol(_tasksGrid, "Статус", "Status"); AddCol(_tasksGrid, "Срок", "DeadlineText"); AddCol(_tasksGrid, "Просрочена", "IsOverdue");
    }
    private static int PriorityRank(string p) => p switch { "Критический" => 4, "Высокий" => 3, "Средний" => 2, _ => 1 };
    private static void AddCol(DataGrid g, string header, string path) => g.Columns.Add(new DataGridTextColumn { Header = header, Binding = new Binding(path), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
    private void RefreshEvents() { _eventsGrid.ItemsSource = null; _eventsGrid.ItemsSource = _data.Events.OrderBy(e => e.StartDateTime).ToList(); _eventsGrid.Columns.Clear(); _eventsGrid.AutoGenerateColumns = false; AddCol(_eventsGrid, "Название", "Title"); AddCol(_eventsGrid, "Начало", "StartDateTime"); AddCol(_eventsGrid, "Окончание", "EndDateTime"); AddCol(_eventsGrid, "Место", "Location"); AddCol(_eventsGrid, "Описание", "Description"); }
    private void RefreshCalendar()
    {
        var d = (_calendarDate.SelectedDate ?? DateTime.Today).Date;
        _monthCalendar.DisplayDate = d; _monthCalendar.SelectedDate = d; _monthCalendar.Visibility = _calendarMode == "Месяц" ? Visibility.Visible : Visibility.Collapsed;
        var mode = _calendarMode;
        DateTime from = mode == "Неделя" ? d.AddDays(-(((int)d.DayOfWeek + 6) % 7)) : mode == "Месяц" ? new DateTime(d.Year, d.Month, 1) : d;
        DateTime to = mode == "Неделя" ? from.AddDays(7) : mode == "Месяц" ? from.AddMonths(1) : mode == "День" ? d.AddDays(1) : DateTime.MaxValue;
        var rows = new List<CalendarRow>();
        foreach (var t in _data.Tasks.Where(t => t.Deadline.HasValue && t.Deadline.Value.Date >= from.Date && t.Deadline.Value.Date < to.Date)) rows.Add(new CalendarRow { Id = t.Id, Тип = "Задача", Название = t.Title, Начало = t.Deadline!.Value, Окончание = t.Deadline.Value, Статус = t.Status, Цвет = t.Priority });
        foreach (var e in _data.Events.Where(e => e.StartDateTime >= from && e.StartDateTime < to)) rows.Add(new CalendarRow { Id = e.Id, Тип = "Событие", Название = e.Title, Начало = e.StartDateTime, Окончание = e.EndDateTime, Статус = e.Location, Цвет = e.Color });
        _calendarGrid.ItemsSource = rows.OrderBy(r => r.Начало).ToList(); _calendarGrid.Columns.Clear(); _calendarGrid.AutoGenerateColumns = false; AddCol(_calendarGrid, "Тип", "Тип"); AddCol(_calendarGrid, "Название", "Название"); AddCol(_calendarGrid, "Начало", "Начало"); AddCol(_calendarGrid, "Окончание", "Окончание"); AddCol(_calendarGrid, "Статус / место", "Статус");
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
    private void RefreshReminders() { _remindersGrid.ItemsSource = null; _remindersGrid.ItemsSource = _data.Notifications.OrderByDescending(n => n.CreatedAt).ToList(); _remindersGrid.Columns.Clear(); _remindersGrid.AutoGenerateColumns = false; AddCol(_remindersGrid, "Заголовок", "Title"); AddCol(_remindersGrid, "Сообщение", "Message"); AddCol(_remindersGrid, "Создано", "CreatedAt"); AddCol(_remindersGrid, "Прочитано", "IsRead"); }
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
        var title = Field("Название", task?.Title ?? ""); var desc = Field("Описание", task?.Description ?? "", true); var priority = Combo(new[] { "Низкий", "Средний", "Высокий", "Критический" }); priority.SelectedItem = task?.Priority ?? "Средний"; var status = Combo(new[] { "Новая", "В процессе", "Выполнена", "Отменена" }); status.SelectedItem = task?.Status ?? "Новая"; var due = new DatePicker { SelectedDate = task?.Deadline ?? defaultDate, FontSize = 15, Margin = new Thickness(4) }; var start = new DatePicker { SelectedDate = task?.StartDate, FontSize = 15, Margin = new Thickness(4) }; var cat = Combo(new[] { "Без категории" }.Concat(_data.Categories.Select(c => c.Name))); cat.SelectedItem = CategoryName(task?.CategoryId); var reminder = new ReminderPicker(task?.ReminderAt, task?.Deadline ?? defaultDate);
        var panel = DialogPanel(("Название", title), ("Описание", desc), ("Приоритет", priority), ("Статус", status), ("Дата начала", start), ("Срок выполнения", due), ("Категория", cat), ("", reminder));
        if (!ShowDialog("Задача", panel)) return; if (string.IsNullOrWhiteSpace(title.Text)) { MessageBox.Show("Название обязательно."); return; }
        if (!reminder.TryGetValue(out var reminderAt, out var reminderError)) { MessageBox.Show(reminderError, "Некорректное напоминание", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        if (!reminderAt.HasValue && due.SelectedDate.HasValue && _data.Settings.DefaultReminderMinutes > 0) reminderAt = due.SelectedDate.Value.Date.AddHours(9).AddMinutes(-_data.Settings.DefaultReminderMinutes);
        bool isNew = task == null;
        if (isNew) { task = new TaskItem { Id = NextTaskId(), CreatedAt = DateTime.Now }; _data.Tasks.Add(task); }
        task.Title = title.Text.Trim(); task.Description = desc.Text; task.Priority = priority.SelectedItem?.ToString() ?? "Средний"; task.Status = status.SelectedItem?.ToString() ?? "Новая"; task.StartDate = start.SelectedDate; task.Deadline = due.SelectedDate; task.CategoryId = _data.Categories.FirstOrDefault(c => c.Name == cat.SelectedItem?.ToString())?.Id; task.ReminderAt = reminderAt; Save(); RefreshAll();
    }
    private void EditEvent(CalendarEvent? ev, DateTime? defaultDate = null)
    {
        var title = Field("Название", ev?.Title ?? ""); var desc = Field("Описание", ev?.Description ?? "", true); var date = new DatePicker { SelectedDate = ev?.StartDateTime.Date ?? defaultDate ?? DateTime.Today, FontSize = 15, Margin = new Thickness(4) }; var start = Field("Время начала (HH:mm)", (ev?.StartDateTime ?? (defaultDate ?? DateTime.Today).AddHours(9)).ToString("HH:mm")); var end = Field("Время окончания (HH:mm)", (ev?.EndDateTime ?? (defaultDate ?? DateTime.Today).AddHours(10)).ToString("HH:mm")); var location = Field("Место", ev?.Location ?? ""); var color = Field("Цвет HEX", ev?.Color ?? "#0EA5E9"); var cat = Combo(new[] { "Без категории" }.Concat(_data.Categories.Select(c => c.Name))); cat.SelectedItem = CategoryName(ev?.CategoryId); var reminder = new ReminderPicker(ev?.ReminderAt, ev?.StartDateTime.Date ?? defaultDate);
        var panel = DialogPanel(("Название", title), ("Описание", desc), ("Дата", date), ("Время начала", start), ("Время окончания", end), ("Место", location), ("Цвет HEX", color), ("Категория", cat), ("", reminder));
        if (!ShowDialog("Календарное событие", panel)) return;
        if (string.IsNullOrWhiteSpace(title.Text) || !TimeSpan.TryParse(start.Text, out var ts) || !TimeSpan.TryParse(end.Text, out var te)) { MessageBox.Show("Проверьте название и формат времени HH:mm."); return; }
        if (!reminder.TryGetValue(out var reminderAt, out var reminderError)) { MessageBox.Show(reminderError, "Некорректное напоминание", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        if (!date.SelectedDate.HasValue) { MessageBox.Show("Выберите дату события."); return; }
        var begin = date.SelectedDate.Value.Date + ts; var finish = date.SelectedDate.Value.Date + te; if (!reminderAt.HasValue && _data.Settings.DefaultReminderMinutes > 0) reminderAt = begin.AddMinutes(-_data.Settings.DefaultReminderMinutes); if (finish <= begin) { MessageBox.Show("Окончание должно быть позже начала."); return; }
        if (ev == null) { ev = new CalendarEvent { Id = NextEventId() }; _data.Events.Add(ev); }
        ev.Title = title.Text.Trim(); ev.Description = desc.Text; ev.StartDateTime = begin; ev.EndDateTime = finish; ev.Location = location.Text;
        if (!System.Text.RegularExpressions.Regex.IsMatch(color.Text, @"^#[0-9A-Fa-f]{6}$")) { MessageBox.Show("Цвет должен быть в формате #RRGGBB."); return; }
        ev.Color = color.Text; ev.CategoryId = _data.Categories.FirstOrDefault(c => c.Name == cat.SelectedItem?.ToString())?.Id; ev.ReminderAt = reminderAt; Save(); RefreshAll();
    }
    private static TextBox Field(string label, string value, bool multiline = false) => new() { Text = value, Width = 320, Height = multiline ? 65 : 34, FontSize = 15, AcceptsReturn = multiline, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4) };
    private static StackPanel DialogPanel(params (string, Control)[] fields) { var p = new StackPanel { Margin = new Thickness(12) }; foreach (var f in fields) { p.Children.Add(new TextBlock { Text = f.Item1, FontSize = 15, Margin = new Thickness(4, 5, 4, 0) }); p.Children.Add(f.Item2); } return p; }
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
    private void DeleteTask() { if (_tasksGrid.SelectedItem is not TaskItem t) return; if (MessageBox.Show($"Удалить задачу «{t.Title}»?", "Удаление", MessageBoxButton.YesNo) == MessageBoxResult.Yes) { _data.Tasks.Remove(t); Save(); RefreshAll(); } }
    private void SetTaskStatus(string status) { if (_tasksGrid.SelectedItem is not TaskItem t) return; t.Status = status; Save(); RefreshAll(); }
    private void DeleteEvent() { if (_eventsGrid.SelectedItem is CalendarEvent e && MessageBox.Show($"Удалить событие «{e.Title}»?", "Удаление", MessageBoxButton.YesNo) == MessageBoxResult.Yes) { _data.Events.Remove(e); Save(); RefreshAll(); } }
    private void EditCategory(Category? c) { var name = Field("Название", c?.Name ?? ""); var color = Field("Цвет HEX", c?.Color ?? "#6366F1"); if (!ShowDialog("Категория", DialogPanel(("Название", name), ("Цвет", color)))) return; if (string.IsNullOrWhiteSpace(name.Text) || !System.Text.RegularExpressions.Regex.IsMatch(color.Text, @"^#[0-9A-Fa-f]{6}$")) { MessageBox.Show("Введите название и цвет в формате #RRGGBB."); return; } if (c == null) { c = new Category { Id = NextCategoryId() }; _data.Categories.Add(c); } c.Name = name.Text.Trim(); c.Color = color.Text; Save(); RefreshAll(); }
    private void DeleteCategory() { if (_categoriesGrid.SelectedItem is not Category c) return; if (MessageBox.Show($"Удалить категорию «{c.Name}»? Связи с задачами и событиями будут сброшены.", "Удаление", MessageBoxButton.YesNo) == MessageBoxResult.Yes) { _data.Categories.Remove(c); foreach (var t in _data.Tasks.Where(t => t.CategoryId == c.Id)) t.CategoryId = null; foreach (var e in _data.Events.Where(e => e.CategoryId == c.Id)) e.CategoryId = null; Save(); RefreshAll(); } }
    private void CheckReminders()
    {
        var now = DateTime.Now; bool added = false;
        foreach (var t in _data.Tasks.Where(t => t.ReminderAt.HasValue && t.ReminderAt.Value <= now && !t.IsCompleted)) { _data.Notifications.Add(new NotificationItem { Id = _data.Notifications.Count == 0 ? 1 : _data.Notifications.Max(n => n.Id) + 1, Title = "Напоминание о задаче", Message = t.Title }); t.ReminderAt = null; added = true; }
        foreach (var e in _data.Events.Where(e => e.ReminderAt.HasValue && e.ReminderAt.Value <= now)) { _data.Notifications.Add(new NotificationItem { Id = _data.Notifications.Count == 0 ? 1 : _data.Notifications.Max(n => n.Id) + 1, Title = "Напоминание о событии", Message = e.Title }); e.ReminderAt = null; added = true; }
        if (added) { Save(); RefreshReminders(); RefreshDashboard(); if (IsVisible) MessageBox.Show("Появились новые напоминания. Откройте раздел «Напоминания».", "TaskFlow", MessageBoxButton.OK, MessageBoxImage.Information); }
    }
    private sealed class CalendarRow { public int Id { get; set; } public string Тип { get; set; } = ""; public string Название { get; set; } = ""; public DateTime Начало { get; set; } public DateTime Окончание { get; set; } public string Статус { get; set; } = ""; public string Цвет { get; set; } = ""; }
}