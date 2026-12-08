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
    private readonly TaskManager _taskManager;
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
        _taskManager = new TaskManager(_data);
        _data.Settings.UserName = _currentUser.Username;
        Title = $"TaskFlow — {_currentUser.Username}";
        if (_data.Categories.Count == 0) _data.Categories.AddRange(new[] { new Category { Id = 1, Name = "Работа", Color = "#6366F1" }, new Category { Id = 2, Name = "Учёба", Color = "#0EA5E9" }, new Category { Id = 3, Name = "Личное", Color = "#16A34A" }, new Category { Id = 4, Name = "Спорт", Color = "#F97316" }, new Category { Id = 5, Name = "Отдых", Color = "#A855F7" } });
        if (_data.Tasks.Count == 0 && _data.Events.Count == 0) { _data.Tasks.Add(new TaskItem { Id = NextTaskId(), Title = "Познакомиться с TaskFlow", Priority = "Средний", Deadline = DateTime.Today.AddDays(1), CreatedAt = DateTime.Now });
            Save();
        }
        BuildShell();
        RefreshAll();
        _timer.Tick += (_, _) => CheckReminders();
        _timer.Start();
        Closing += (_, _) => Save();
    }
    private static DataGrid GridView() => new() { AutoGenerateColumns = true, IsReadOnly = true, CanUserAddRows = false, FontSize = 15, Margin = new Thickness(5), SelectionMode = DataGridSelectionMode.Single };
    private static ComboBox Combo(IEnumerable<string> values) { var c = new ComboBox { ItemsSource = values, SelectedIndex = 0, MinWidth = 150, FontSize = 15, Margin = new Thickness(4), Padding = new Thickness(5) };
        return c;
    }
    private static Button Btn(string text, RoutedEventHandler action) { var b = new Button { Content = text, FontSize = 15, Padding = new Thickness(14, 8, 14, 8), Margin = new Thickness(4), Background = new SolidColorBrush(Color.FromRgb(99, 102, 241)), Foreground = Brushes.White, BorderThickness = new Thickness(0), Cursor = System.Windows.Input.Cursors.Hand };
        b.Click += action;
        return b;
    }
    private static TextBlock Heading(string text) => new() { Text = text, FontSize = 26, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(30, 41, 59)), Margin = new Thickness(8, 12, 8, 12) };
    private void BuildShell()
    {
        Root.Children.Clear();
        var layout = new Grid();
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(255) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Root.Children.Add(layout);

        var side = new StackPanel { Background = new SolidColorBrush(Color.FromRgb(30, 41, 59)), Margin = new Thickness(0) };
        Grid.SetColumn(side, 0);
        layout.Children.Add(side);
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

        Grid.SetColumn(_pageHost, 1);
        layout.Children.Add(_pageHost);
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
    private void ShowPage(string name) { if (_pages.TryGetValue(name, out var page)) { _pageHost.Content = page;
            if (name == "Календарь" && page is CalendarWindow calendar) calendar.RefreshView();
    } }
    private StackPanel Page(string title) { var p = new StackPanel { Margin = new Thickness(22) };
        p.Children.Add(Heading(title));
        return p;
    }
}
