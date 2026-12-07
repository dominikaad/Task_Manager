using System;
using System.Windows;
using TaskFlow.Models;
using TaskFlow.Services;

namespace TaskFlow;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        try
        {
            AccountStorageService.Initialize();
            var authWindow = new AuthWindow();
            MainWindow = authWindow;
            bool? authenticated = authWindow.ShowDialog();

            if (authenticated != true || authWindow.AuthenticatedUser is not AuthenticatedUser user)
            {
                Shutdown();
                return;
            }

            TaskStorageService.InitializeForUser(user.Id, user.IsFirstAccount);
            var mainWindow = new MainWindow(user);
            MainWindow = mainWindow;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось запустить TaskFlow: " + ex.Message,
                "Ошибка запуска", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }
}
