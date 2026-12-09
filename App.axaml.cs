using Aniki.Services.Anime;
using Aniki.Services.Interfaces;
using Aniki.Views;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core.Plugins;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Aniki.Misc;

namespace Aniki;

internal sealed class App : Application
{
    public override void Initialize()
    {
        DependencyInjection.Instance.BuildServiceProvider();
        AvaloniaXamlLoader.Load(this);
    }
    
    public void Reset()
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop) return;
        
        Window? oldWindow = desktop.MainWindow;

        AnimeService.IsLoggedIn = false;
        DependencyInjection.Instance.Logout();
        
        desktop.MainWindow = new LoginWindow();
        desktop.MainWindow.Show();
        
        oldWindow?.Close();
        
    }

    public override void OnFrameworkInitializationCompleted()
    {
        Dispatcher.UIThread.UnhandledException += OnUnhandledException;

        _ = PostInitialization();
    }

    private async Task PostInitialization()
    {
        BindingPlugins.DataValidators.RemoveAt(0);
        
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownRequested += OnShutdownRequested;
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            desktop.MainWindow = new LoginWindow();

            _ = AppUpdater.Instance.DownloadAsync();
        }
        
        DependencyInjection.Instance.ServiceProvider!.GetService<ITokenService>()?.Init();

        AppDomain.CurrentDomain.UnhandledException += (_, e) => Console.WriteLine(e.ExceptionObject);
        
        base.OnFrameworkInitializationCompleted();
    }

    private async void OnShutdownRequested(object? sender, ShutdownRequestedEventArgs e)
    {
        e.Cancel = true;
        
        try
        {
            await DependencyInjection.Instance.ServiceProvider!.GetRequiredService<ISaveService>().SaveAllCaches().ConfigureAwait(true);

            if (sender is not IClassicDesktopStyleApplicationLifetime lifetime) return;
            lifetime.ShutdownRequested -= OnShutdownRequested;
            AppUpdater.ApplyPendingOnExit();
            lifetime.Shutdown();
        }
        catch
        {
            // ignored
        }
    }
    
    public static void ShowMainWindow()
    {
        if (Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: { } window }) return;
        window.ShowInTaskbar = true;
        window.Show();
        if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Maximized;
        window.Activate();
    }

    private void TrayIcon_OnClicked(object? sender, EventArgs e) => ShowMainWindow();

    private void TrayQuit_OnClick(object? sender, EventArgs e) =>
        (ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.TryShutdown();

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Console.WriteLine(e.Exception);

        e.Handled = true;
    }
}
