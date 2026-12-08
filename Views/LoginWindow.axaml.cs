using Aniki.Services.Interfaces;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace Aniki.Views;

internal sealed partial class LoginWindow : Window
{
    private readonly LoginViewModel _viewModel;
    private readonly bool _startMinimized;

    public LoginWindow()
    {
        _viewModel = DependencyInjection.Instance.ServiceProvider!.GetRequiredService<LoginViewModel>();

        SettingsConfig? config = DependencyInjection.Instance.ServiceProvider!
            .GetRequiredService<ISaveService>().GetSettingsConfig();
        _startMinimized = config?.StartMinimized == true;

        if (_startMinimized)
        {
            WindowState = WindowState.Minimized;
            ShowInTaskbar = false;
        }

        InitializeComponent();
#if DEBUG
        this.AttachDevTools();
#endif

        _viewModel.NavigateToMainRequested += OnNavigateToMainRequested;

        DataContext = _viewModel;

        Loaded += LoginWindow_Loaded;
        Closing += OnClosing;
    }

    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        _viewModel.NavigateToMainRequested -= OnNavigateToMainRequested;
        if (e.CloseReason == WindowCloseReason.WindowClosing
            && Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && desktop.MainWindow == this)
            desktop.TryShutdown();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private async void LoginWindow_Loaded(object? sender, RoutedEventArgs e)
    {
        await _viewModel.CheckExistingLoginAsync().ConfigureAwait(true);
    }

    private void OnNavigateToMainRequested(object? sender, EventArgs e)
    {
        MainWindow mainWindow = new();

        if (_startMinimized)
        {
            mainWindow.WindowState = WindowState.Minimized;
            mainWindow.ShowInTaskbar = false;
            mainWindow.Loaded += (_, _) => mainWindow.Hide();
        }

        if (Application.Current!.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = mainWindow;
        }
        mainWindow.Show();
        Close();
    }
}