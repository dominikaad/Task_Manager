using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TaskFlow.Views;

/// <summary>
/// Удобный ввод даты и времени напоминания без необходимости запоминать формат даты.
/// Если переключатель выключен, приложение использует стандартное поведение напоминаний.
/// </summary>
public sealed class ReminderPicker : GroupBox
{
    private readonly CheckBox _enabled;
    private readonly DatePicker _datePicker;
    private readonly ComboBox _timePicker;

    public ReminderPicker(DateTime? value = null, DateTime? suggestedDate = null)
    {
        Header = "Напоминание";
        Margin = new Thickness(4, 8, 4, 8);
        Padding = new Thickness(10);
        BorderBrush = new SolidColorBrush(Color.FromRgb(203, 213, 225));

        _enabled = new CheckBox
        {
            Content = "Установить напоминание вручную",
            IsChecked = value.HasValue,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 8)
        };

        _datePicker = new DatePicker
        {
            SelectedDate = value?.Date ?? suggestedDate?.Date ?? DateTime.Today,
            MinWidth = 150,
            Margin = new Thickness(0, 3, 10, 3),
            ToolTip = "Выберите дату напоминания"
        };

        _timePicker = new ComboBox
        {
            IsEditable = true,
            IsTextSearchEnabled = false,
            MinWidth = 105,
            Margin = new Thickness(0, 3, 0, 3),
            ToolTip = "Выберите время или введите его в формате ЧЧ:ММ",
            ItemsSource = Enumerable.Range(0, 96)
                .Select(i => TimeSpan.FromMinutes(i * 15).ToString(@"hh\:mm"))
                .ToArray(),
            Text = value?.ToString("HH:mm") ?? "09:00"
        };

        var dateTimePanel = new StackPanel { Orientation = Orientation.Horizontal };
        var datePanel = new StackPanel();
        datePanel.Children.Add(new TextBlock { Text = "Дата", Foreground = Brushes.Gray, FontSize = 12 });
        datePanel.Children.Add(_datePicker);
        var timePanel = new StackPanel();
        timePanel.Children.Add(new TextBlock { Text = "Время", Foreground = Brushes.Gray, FontSize = 12 });
        timePanel.Children.Add(_timePicker);
        dateTimePanel.Children.Add(datePanel);
        dateTimePanel.Children.Add(timePanel);

        var hint = new TextBlock
        {
            Text = "Выберите дату в календаре и время из списка или введите своё (например, 08:45). Если выключить настройку, TaskFlow рассчитает напоминание автоматически по настройкам приложения.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)),
            FontSize = 11,
            Margin = new Thickness(0, 7, 0, 0),
            MaxWidth = 340
        };

        var content = new StackPanel();
        content.Children.Add(_enabled);
        content.Children.Add(dateTimePanel);
        content.Children.Add(hint);
        Content = content;

        _enabled.Checked += (_, _) => UpdateEnabled();
        _enabled.Unchecked += (_, _) => UpdateEnabled();
        UpdateEnabled();
    }

    public bool TryGetValue(out DateTime? value, out string error)
    {
        value = null;
        error = string.Empty;
        if (_enabled.IsChecked != true)
            return true;

        if (!_datePicker.SelectedDate.HasValue)
        {
            error = "Выберите дату напоминания.";
            return false;
        }

        if (!TimeSpan.TryParseExact(_timePicker.Text.Trim(), new[] { @"h\:mm", @"hh\:mm" },
                System.Globalization.CultureInfo.InvariantCulture, out var time) ||
            time < TimeSpan.Zero || time >= TimeSpan.FromDays(1))
        {
            error = "Укажите корректное время напоминания в формате ЧЧ:ММ, например 08:45.";
            return false;
        }

        value = _datePicker.SelectedDate.Value.Date.Add(time);
        return true;
    }

    private void UpdateEnabled()
    {
        bool enabled = _enabled.IsChecked == true;
        _datePicker.IsEnabled = enabled;
        _timePicker.IsEnabled = enabled;
        _datePicker.Opacity = enabled ? 1 : 0.55;
        _timePicker.Opacity = enabled ? 1 : 0.55;
    }
}
