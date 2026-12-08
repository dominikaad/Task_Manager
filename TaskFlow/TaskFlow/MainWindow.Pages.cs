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
        var titleBox = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
        titleBox.Children.Add(new TextBlock { Text = "Название задачи", FontSize = 14, Foreground = Brushes.Gray, Margin = new Thickness(4) });
        titleBox.Children.Add(_newTaskTitle);
        addFields.Children.Add(titleBox);
        var priorityBox = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
        priorityBox.Children.Add(new TextBlock { Text = "Приоритет", FontSize = 14, Foreground = Brushes.Gray, Margin = new Thickness(4) });
        priorityBox.Children.Add(_newTaskPriority);
        addFields.Children.Add(priorityBox);
        var deadlineBox = new StackPanel();
        deadlineBox.Children.Add(new TextBlock { Text = "Срок выполнения", FontSize = 14, Foreground = Brushes.Gray, Margin = new Thickness(4) });
        deadlineBox.Children.Add(_newTaskDeadline);
        addFields.Children.Add(deadlineBox);
        addPanel.Children.Add(addFields);
        addPanel.Children.Add(Btn("Добавить задачу", (_, _) => AddTaskFromOriginalForm()));
        addCard.Child = addPanel;
        p.Children.Add(addCard);

        var filterCard = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(10), Padding = new Thickness(20), Margin = new Thickness(0, 0, 0, 18) };
        var filterPanel = new StackPanel();
        filterPanel.Children.Add(new TextBlock { Text = "Поиск и фильтрация", FontSize = 20, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(30, 41, 59)), Margin = new Thickness(0, 0, 0, 12) });
        _search.Width = 260;
        _search.Margin = new Thickness(4, 4, 4, 10);
        _search.ToolTip = "Введите название или описание задачи";
        _search.TextChanged += (_, _) => RefreshTasks();
        filterPanel.Children.Add(_search);
        var filters = new WrapPanel();
        AddFilter(filters, "Приоритет", _priorityFilter, 175);
        AddFilter(filters, "Статус", _statusFilter, 155);
        AddFilter(filters, "Категория", _categoryFilter, 170);
        AddFilter(filters, "Срок", _dateFilter, 160);
        AddFilter(filters, "Сортировка", _sort, 220);
        _statusFilter.SelectionChanged += (_, _) => RefreshTasks();
        _priorityFilter.SelectionChanged += (_, _) => RefreshTasks();
        _categoryFilter.SelectionChanged += (_, _) => RefreshTasks();
        _dateFilter.SelectionChanged += (_, _) => RefreshTasks();
        _sort.SelectionChanged += (_, _) => RefreshTasks();
        filterPanel.Children.Add(filters);
        filterCard.Child = filterPanel;
        p.Children.Add(filterCard);

        p.Children.Add(new TextBlock { Text = "Список задач", FontSize = 22, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(30, 41, 59)), Margin = new Thickness(0, 0, 0, 12) });
        _taskCardsPanel = new StackPanel();
        p.Children.Add(_taskCardsPanel);
        return p;
    }
    private static Border StatCard(string label, TextBlock value, string color)
    {
        value.Text = "0";
        value.FontSize = 30;
        value.FontWeight = FontWeights.Bold;
        value.Foreground = (Brush)new BrushConverter().ConvertFromString(color)!;
        value.Margin = new Thickness(0, 8, 0, 0);
        var content = new StackPanel();
        content.Children.Add(new TextBlock { Text = label, Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)), FontSize = 15 });
        content.Children.Add(value);
        return new Border { Background = Brushes.White, CornerRadius = new CornerRadius(10), Padding = new Thickness(18), Margin = new Thickness(0, 0, 10, 0), Child = content };
    }
    private static void AddFilter(Panel panel, string label, ComboBox combo, double width)
    { var box = new StackPanel { Margin = new Thickness(0, 0, 12, 8) };
        box.Children.Add(new TextBlock { Text = label, FontSize = 14, Foreground = Brushes.Gray, Margin = new Thickness(4, 0, 4, 4) });
        combo.Width = width;
        box.Children.Add(combo);
        panel.Children.Add(box);
    }
    private void AddTaskFromOriginalForm()
    {
        if (string.IsNullOrWhiteSpace(_newTaskTitle.Text)) { MessageBox.Show("Введите название задачи.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        _taskManager.AddTask(_newTaskTitle.Text.Trim(), _newTaskPriority.SelectedItem?.ToString() ?? "Средний", _newTaskDeadline.SelectedDate);
        _newTaskTitle.Clear();
        _newTaskDeadline.SelectedDate = null;
        Save();
        RefreshAll();
    }
    private UIElement BuildCalendar()
    {
        return new CalendarWindow(_data, Save, RefreshAll);
    }

    private UIElement BuildEvents()
    {
        var p = Page("Календарные события");
        var bar = new WrapPanel();
        bar.Children.Add(Btn("＋ Создать событие", (_, _) => EditEvent(null)));
        bar.Children.Add(Btn("Редактировать", (_, _) => { if (_eventsGrid.SelectedItem is CalendarEvent e) EditEvent(e); }));
        bar.Children.Add(Btn("Удалить", (_, _) => DeleteEvent()));
        p.Children.Add(bar);
        p.Children.Add(_eventsGrid);
        return p;
    }
    private UIElement BuildCategories()
    {
        var p = Page("Категории");
        var bar = new WrapPanel();
        bar.Children.Add(Btn("＋ Добавить категорию", (_, _) => EditCategory(null)));
        bar.Children.Add(Btn("Изменить", (_, _) => { if (_categoriesGrid.SelectedItem is Category c) EditCategory(c); }));
        bar.Children.Add(Btn("Удалить", (_, _) => DeleteCategory()));
        p.Children.Add(bar);
        p.Children.Add(_categoriesGrid);
        return p;
    }
    private readonly DataGrid _categoriesGrid = GridView();
    private UIElement BuildReminders() { var p = Page("Напоминания и уведомления");
        var bar = new WrapPanel();
        bar.Children.Add(Btn("Отметить прочитанными", (_, _) => { foreach (var n in _data.Notifications) n.IsRead = true; Save(); RefreshAll(); }));
        bar.Children.Add(Btn("Проверить сейчас", (_, _) => CheckReminders()));
        p.Children.Add(bar);
        p.Children.Add(_remindersGrid);
        return p;
    }
    private UIElement BuildStatistics() { var p = Page("Статистика продуктивности");
        p.Children.Add(_statistics);
        p.Children.Add(Btn("Обновить статистику", (_, _) => RefreshStatistics()));
        return p;
    }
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
        p.Children.Add(new TextBlock { Text = "Текущий пароль", FontSize = 15, Margin = new Thickness(6, 4, 6, 2) });
        p.Children.Add(_currentPassword);
        p.Children.Add(new TextBlock { Text = "Новый пароль (не менее 8 символов)", FontSize = 15, Margin = new Thickness(6, 4, 6, 2) });
        p.Children.Add(_newPassword);
        p.Children.Add(new TextBlock { Text = "Повторите новый пароль", FontSize = 15, Margin = new Thickness(6, 4, 6, 2) });
        p.Children.Add(_confirmNewPassword);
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
        Save();
        RefreshDashboard();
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
        _currentPassword.Clear();
        _newPassword.Clear();
        _confirmNewPassword.Clear();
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
}
