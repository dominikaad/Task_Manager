using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskFlow.Models;
using TaskFlow.Services;

namespace TaskFlow;

public partial class AuthWindow : Window
{
    private TextBox? _usernameBox;
    private PasswordBox? _passwordBox;
    private PasswordBox? _confirmPasswordBox;
    private bool _registrationMode;

    public AuthenticatedUser? AuthenticatedUser { get;
        private set;
    }

    public AuthWindow()
    {
        InitializeComponent();
        BuildLanding();
    }

    private void BuildLanding()
    {
        AuthRoot.Children.Clear();
        var content = new StackPanel();
        var card = CreateCard(content);

        content.Children.Add(new TextBlock
        {
            Text = "TaskFlow", FontSize = 36, FontWeight = FontWeights.Bold,
            Foreground = Brush("#5965E8"), HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 8)
        });
        content.Children.Add(new TextBlock
        {
            Text = "Управляй своим временем", FontSize = 15,
            Foreground = Brush("#64748B"), HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 34)
        });
        content.Children.Add(new TextBlock
        {
            Text = "Добро пожаловать!", FontSize = 24, FontWeight = FontWeights.SemiBold,
            Foreground = Brush("#1E293B"), HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 8)
        });
        content.Children.Add(new TextBlock
        {
            Text = "Войдите в аккаунт или зарегистрируйтесь", FontSize = 13,
            Foreground = Brush("#64748B"), TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 26)
        });
        content.Children.Add(ActionButton("Регистрация", (_, _) => ShowForm(true), true));
        content.Children.Add(ActionButton("Вход", (_, _) => ShowForm(false), false));
        AuthRoot.Children.Add(card);
    }

    private void ShowForm(bool registration)
    {
        _registrationMode = registration;
        AuthRoot.Children.Clear();
        var content = new StackPanel();
        var card = CreateCard(content);

        content.Children.Add(new TextBlock
        {
            Text = registration ? "Создание аккаунта" : "Вход в TaskFlow",
            FontSize = 25, FontWeight = FontWeights.SemiBold, Foreground = Brush("#1E293B"),
            Margin = new Thickness(0, 0, 0, 8)
        });
        content.Children.Add(new TextBlock
        {
            Text = registration ? "Придумайте имя пользователя и пароль." : "Введите данные своего аккаунта.",
            FontSize = 13, Foreground = Brush("#64748B"), Margin = new Thickness(0, 0, 0, 22)
        });

        _usernameBox = AddTextField(content, "Имя пользователя", "Введите имя");
        _passwordBox = AddPasswordField(content, "Пароль", "Введите пароль");
        _confirmPasswordBox = null;
        if (registration)
        _confirmPasswordBox = AddPasswordField(content, "Повторите пароль", "Введите пароль ещё раз");

        var submit = ActionButton(registration ? "Зарегистрироваться" : "Войти", Submit, true);
        submit.Margin = new Thickness(0, 18, 0, 8);
        content.Children.Add(submit);
        content.Children.Add(ActionButton("Назад", (_, _) => BuildLanding(), false));
        AuthRoot.Children.Add(card);
        _usernameBox.Focus();
    }

    private TextBox AddTextField(StackPanel content, string label, string placeholder)
    {
        content.Children.Add(FieldLabel(label));
        var box = new TextBox
        {
            Height = 40, FontSize = 14, Padding = new Thickness(10, 7, 10, 7),
            Margin = new Thickness(0, 0, 0, 14), Background = Brushes.White,
            BorderBrush = Brush("#CBD5E1"), BorderThickness = new Thickness(1),
            ToolTip = placeholder
        };
        content.Children.Add(box);
        return box;
    }

    private PasswordBox AddPasswordField(StackPanel content, string label, string placeholder)
    {
        content.Children.Add(FieldLabel(label));
        var box = new PasswordBox
        {
            Height = 40, FontSize = 14, Padding = new Thickness(10, 7, 10, 7),
            Margin = new Thickness(0, 0, 0, 14), Background = Brushes.White,
            BorderBrush = Brush("#CBD5E1"), BorderThickness = new Thickness(1),
            ToolTip = placeholder
        };
        content.Children.Add(box);
        return box;
    }

    private void Submit(object sender, RoutedEventArgs e)
    {
        string username = _usernameBox?.Text.Trim() ?? string.Empty;
        string password = _passwordBox?.Password ?? string.Empty;

        if (_registrationMode)
        {
            if (password != (_confirmPasswordBox?.Password ?? string.Empty))
            {
                MessageBox.Show("Пароли не совпадают.", "Регистрация", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!AccountStorageService.TryRegister(username, password, out var created, out var error))
            {
                MessageBox.Show(error, "Регистрация", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            AuthenticatedUser = created;
        }
        else
        {
            if (!AccountStorageService.TryLogin(username, password, out var existing))
            {
                MessageBox.Show("Неверное имя пользователя или пароль.", "Вход", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            AuthenticatedUser = existing;
        }

        DialogResult = true;
    }

    private static Border CreateCard(StackPanel content)
    {
        var border = new Border
        {
            Width = 390, Padding = new Thickness(30), CornerRadius = new CornerRadius(18),
            Background = Brushes.White, BorderBrush = Brush("#E2E8F0"),
            BorderThickness = new Thickness(1),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        border.Child = content;
        return border;
    }

    private static TextBlock FieldLabel(string text) => new()
    {
        Text = text, FontSize = 13, FontWeight = FontWeights.SemiBold,
        Foreground = Brush("#334155"), Margin = new Thickness(0, 0, 0, 6)
    };

    private static Button ActionButton(string text, RoutedEventHandler action, bool primary)
    {
        var button = new Button
        {
            Content = text, Height = 44, Margin = new Thickness(0, 6, 0, 6),
            FontSize = 14, FontWeight = FontWeights.SemiBold,
            Background = primary ? Brush("#6265E8") : Brush("#F1F5F9"),
            Foreground = primary ? Brushes.White : Brush("#334155"),
            BorderThickness = new Thickness(0), Cursor = System.Windows.Input.Cursors.Hand
        };
        button.Click += action;
        return button;
    }

    private static SolidColorBrush Brush(string color) =>
    (SolidColorBrush)new BrushConverter().ConvertFromString(color)!;
}
