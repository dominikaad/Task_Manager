using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace TaskFlow.Services;

/// <summary>Applies a consistent light/dark palette to dynamically-created WPF controls.</summary>
public static class ThemeStyler
{
    public static readonly Color DarkBackground = Color.FromRgb(15, 23, 42);
    public static readonly Color DarkSurface = Color.FromRgb(30, 41, 59);
    public static readonly Color DarkInput = Color.FromRgb(51, 65, 85);
    public static readonly Color DarkText = Color.FromRgb(226, 232, 240);
    public static readonly Color DarkMuted = Color.FromRgb(148, 163, 184);
    public static readonly Color DarkBorder = Color.FromRgb(71, 85, 105);

    public static void Apply(DependencyObject root, bool dark)
    {
        if (root == null) return;
        Visit(root, dark);
    }

    private static void Visit(DependencyObject node, bool dark)
    {
        if (node is FrameworkElement element)
        {
            var background = dark ? DarkBackground : Color.FromRgb(244, 246, 250);
            var surface = dark ? DarkSurface : Colors.White;
            var input = dark ? DarkInput : Colors.White;
            var foreground = dark ? DarkText : Color.FromRgb(30, 41, 59);
            var muted = dark ? DarkMuted : Color.FromRgb(100, 116, 139);
            var border = dark ? DarkBorder : Color.FromRgb(226, 232, 240);

            switch (element)
            {
                case TextBlock text:
                    if (IsNeutral(text.Foreground) && !IsWhite(text.Foreground))
                        text.Foreground = new SolidColorBrush(IsMuted(text.Foreground) ? muted : foreground);
                    break;
                case Window window:
                    window.Background = new SolidColorBrush(background);
                    break;
                case GroupBox groupBox:
                    groupBox.Background = new SolidColorBrush(surface);
                    groupBox.Foreground = new SolidColorBrush(foreground);
                    groupBox.BorderBrush = new SolidColorBrush(border);
                    break;
                case DataGrid grid:
                    grid.Background = new SolidColorBrush(surface);
                    grid.Foreground = new SolidColorBrush(foreground);
                    grid.RowBackground = new SolidColorBrush(surface);
                    grid.AlternatingRowBackground = new SolidColorBrush(dark ? Color.FromRgb(37, 50, 70) : Color.FromRgb(248, 250, 252));
                    grid.HorizontalGridLinesBrush = new SolidColorBrush(border);
                    grid.VerticalGridLinesBrush = new SolidColorBrush(border);
                    grid.BorderBrush = new SolidColorBrush(border);
                    grid.ColumnHeaderStyle = HeaderStyle(dark);
                    break;
                case TextBox textBox:
                    textBox.Background = new SolidColorBrush(input);
                    textBox.Foreground = new SolidColorBrush(foreground);
                    textBox.CaretBrush = new SolidColorBrush(foreground);
                    textBox.BorderBrush = new SolidColorBrush(border);
                    break;
                case ComboBox combo:
                    combo.Background = new SolidColorBrush(input);
                    combo.Foreground = new SolidColorBrush(foreground);
                    combo.BorderBrush = new SolidColorBrush(border);
                    break;
                case DatePicker datePicker:
                    datePicker.Background = new SolidColorBrush(input);
                    datePicker.Foreground = new SolidColorBrush(foreground);
                    datePicker.BorderBrush = new SolidColorBrush(border);
                    datePicker.CalendarStyle = CalendarStyle(dark);
                    break;
                case Calendar calendar:
                    calendar.Background = new SolidColorBrush(surface);
                    calendar.Foreground = new SolidColorBrush(foreground);
                    calendar.BorderBrush = new SolidColorBrush(border);
                    calendar.CalendarDayButtonStyle = CalendarDayStyle(dark);
                    calendar.CalendarButtonStyle = CalendarNavigationButtonStyle(dark);
                    break;
                case ComboBoxItem comboItem:
                    comboItem.Background = new SolidColorBrush(surface);
                    comboItem.Foreground = new SolidColorBrush(foreground);
                    break;
                case CheckBox checkBox:
                    checkBox.Foreground = new SolidColorBrush(foreground);
                    break;
                case RadioButton radio:
                    radio.Foreground = new SolidColorBrush(foreground);
                    break;
                case ListBox list:
                    list.Background = new SolidColorBrush(surface);
                    list.Foreground = new SolidColorBrush(foreground);
                    list.BorderBrush = new SolidColorBrush(border);
                    break;
                case ListBoxItem listItem:
                    listItem.Foreground = new SolidColorBrush(foreground);
                    listItem.Background = new SolidColorBrush(surface);
                    break;
                case Button button:
                    if (button.Background != Brushes.Transparent && IsNeutral(button.Background))
                    {
                        button.Background = new SolidColorBrush(surface);
                        button.Foreground = new SolidColorBrush(foreground);
                        button.BorderBrush = new SolidColorBrush(border);
                    }
                    break;
                case Border card:
                    if (IsNeutral(card.Background)) card.Background = new SolidColorBrush(surface);
                    if (card.BorderBrush == null || IsNeutral(card.BorderBrush)) card.BorderBrush = new SolidColorBrush(border);
                    break;
                case ScrollViewer scroll:
                    scroll.Background = new SolidColorBrush(background);
                    break;
                case Panel panel:
                    // Preserve explicitly colored navigation and accent panels.
                    if (panel.Background == null || panel.Background == Brushes.Transparent)
                        panel.Background = Brushes.Transparent;
                    break;
            }
        }

        foreach (var child in LogicalTreeHelper.GetChildren(node))
            if (child is DependencyObject dependencyChild)
                Visit(dependencyChild, dark);
    }

    private static Style CalendarStyle(bool dark)
    {
        var style = new Style(typeof(Calendar));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(dark ? DarkSurface : Colors.White)));
        style.Setters.Add(new Setter(Control.ForegroundProperty, new SolidColorBrush(dark ? DarkText : Color.FromRgb(30,41,59))));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, new SolidColorBrush(dark ? DarkBorder : Color.FromRgb(226,232,240))));
        style.Setters.Add(new Setter(Calendar.CalendarDayButtonStyleProperty, CalendarDayStyle(dark)));
        style.Setters.Add(new Setter(Calendar.CalendarButtonStyleProperty, CalendarNavigationButtonStyle(dark)));
        return style;
    }

    private static Style CalendarDayStyle(bool dark)
    {
        var style = new Style(typeof(CalendarDayButton));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(dark ? DarkSurface : Colors.White)));
        style.Setters.Add(new Setter(Control.ForegroundProperty, new SolidColorBrush(dark ? DarkText : Color.FromRgb(30,41,59))));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, new SolidColorBrush(dark ? DarkBorder : Color.FromRgb(226,232,240))));
        return style;
    }

    private static Style CalendarNavigationButtonStyle(bool dark)
    {
        var style = new Style(typeof(CalendarButton));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(dark ? DarkInput : Color.FromRgb(241,245,249))));
        style.Setters.Add(new Setter(Control.ForegroundProperty, new SolidColorBrush(dark ? DarkText : Color.FromRgb(51,65,85))));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, new SolidColorBrush(dark ? DarkBorder : Color.FromRgb(226,232,240))));
        return style;
    }

    private static Style HeaderStyle(bool dark)
    {
        var style = new Style(typeof(DataGridColumnHeader));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(dark ? DarkInput : Color.FromRgb(241, 245, 249))));
        style.Setters.Add(new Setter(Control.ForegroundProperty, new SolidColorBrush(dark ? DarkText : Color.FromRgb(51, 65, 85))));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, new SolidColorBrush(dark ? DarkBorder : Color.FromRgb(226, 232, 240))));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 6, 8, 6)));
        return style;
    }

    private static bool IsMuted(Brush brush)
    {
        if (brush is not SolidColorBrush solid) return false;
        var c = solid.Color;
        return c.R > 75 && c.G > 75 && c.B > 75 && !(c.R > 220 && c.G > 220 && c.B > 220) && (Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B)) < 45);
    }

    private static bool IsWhite(Brush? brush)
    {
        if (brush is not SolidColorBrush solid) return false;
        return solid.Color.R > 245 && solid.Color.G > 245 && solid.Color.B > 245;
    }

    private static bool IsNeutral(Brush? brush)
    {
        if (brush == null || brush == Brushes.Transparent) return true;
        if (brush is not SolidColorBrush solid) return false;
        var c = solid.Color;
        return Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B)) < 48;
    }
}
