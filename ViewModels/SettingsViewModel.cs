using System.Collections.ObjectModel;
using Aniki.Services.Anime;
using Aniki.Services.Interfaces;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Win32;

namespace Aniki.ViewModels;

internal sealed partial class SettingsViewModel : ViewModelBase
{
    [ObservableProperty] public partial bool StartMinimized { get; set; }
    [ObservableProperty] public partial bool EnableDiscordPresence { get; set; } = true;
    [ObservableProperty] public partial bool EnableEpisodeNotifications { get; set; } = true;
    [ObservableProperty] public partial bool UseBuiltInDownloader { get; set; } = true;
    [ObservableProperty] public partial string? EpisodesFolder { get; set; }
    [ObservableProperty] public partial long CacheSize { get; set; }
    [ObservableProperty] public partial bool IsClearingCache { get; set; }
    
    public bool AutoStart
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                ChangeAutoStart(value);
            }
        }
    }

    private readonly ISaveService _saveService;
    private readonly IAnimeService _animeService;
    private readonly IAbsoluteEpisodeParser _absoluteEpisodeParser;
    private readonly IVideoPlayerService _videoPlayerService;
    private readonly IDiscordService _discordService;

    public ObservableCollection<VideoPlayerOption> AvailablePlayers => _videoPlayerService.AvailablePlayers;

    public VideoPlayerOption? SelectedPlayer
    {
        get => _videoPlayerService.SelectedPlayer;
        set
        {
            if (_videoPlayerService.SelectedPlayer == value) return;
            
            _videoPlayerService.SelectedPlayer = value;
            OnPropertyChanged();
        }
    }

    public SettingsViewModel(
        ISaveService saveService,
        IAnimeService animeService,
        IAbsoluteEpisodeParser absoluteEpisodeParser,
        IVideoPlayerService videoPlayerService,
        IDiscordService discordService)
    {
        _saveService = saveService;
        _animeService = animeService;
        _absoluteEpisodeParser = absoluteEpisodeParser;
        _videoPlayerService = videoPlayerService;
        _discordService = discordService;
        
        LoadSettings();
    }

    public void LoadSettings()
    {
        SettingsConfig? config = _saveService.GetSettingsConfig();

        if (config == null)
        {
            AutoStart = false;
            StartMinimized = false;
            EnableDiscordPresence = true;
            EnableEpisodeNotifications = true;
            UseBuiltInDownloader = true;
            EpisodesFolder = _saveService.DefaultEpisodesFolder;
        }
        else
        {
            AutoStart = config.AutoStart;
            StartMinimized = config.StartMinimized;
            EnableDiscordPresence = config.EnableDiscordPresence;
            EnableEpisodeNotifications = config.EnableEpisodeNotifications;
            UseBuiltInDownloader = config.UseBuiltInDownloader;
            EpisodesFolder = config.EpisodesFolder;

            if (string.IsNullOrEmpty(config.PreferredVideoPlayerPath)) return;
            
            VideoPlayerOption? match = AvailablePlayers
                .FirstOrDefault(p => p.ExecutablePath == config.PreferredVideoPlayerPath);
            if (match != null)
                SelectedPlayer = match;
        }
    }

    [RelayCommand]
    [Obsolete]
    private async Task BrowseEpisodesFolder()
    {
        OpenFolderDialog dlg = new() { Title = "Select Download Folder", Directory = EpisodesFolder };
        Window? window = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Windows
                         .FirstOrDefault(w => w.DataContext == this) ??
                         (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

        if (window != null)
        {
            string? result = await dlg.ShowAsync(window).ConfigureAwait(true);
            if (!string.IsNullOrEmpty(result))
                EpisodesFolder = result;
        }
    }

#if DEBUG
    private const bool IsDevBuild = true;
#else
    private const bool IsDevBuild = false;
#endif

    private static void ChangeAutoStart(bool newValue)
    {
        if (!OperatingSystem.IsWindows() || IsDevBuild) return;

        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
        if (newValue)
        {
            string exePath = Environment.ProcessPath ?? "";
            key?.SetValue("Aniki", $"\"{exePath}\" --background");
        }
        else
        {
            key?.DeleteValue("Aniki", false);
        }
    }

    [RelayCommand]
    private async Task ClearCache()
    {
        IsClearingCache = true;
        try
        {
            await _animeService.ClearCachesAsync().ConfigureAwait(true);
            _absoluteEpisodeParser.ClearIndex();
            WeakReferenceMessenger.Default.Send(new CacheClearedMessage());
        }
        finally
        {
            IsClearingCache = false;
        }
    }

    [RelayCommand]
    private void Save()
    {
        SettingsConfig config = new()
        {
            AutoStart = AutoStart,
            StartMinimized = StartMinimized,
            EnableDiscordPresence = EnableDiscordPresence,
            EnableEpisodeNotifications = EnableEpisodeNotifications,
            UseBuiltInDownloader = UseBuiltInDownloader,
            EpisodesFolder = EpisodesFolder,
            PreferredVideoPlayerPath = SelectedPlayer?.ExecutablePath
        };

        _saveService.SaveSettings(config);

        _discordService.SetEnabled(EnableDiscordPresence);

        WeakReferenceMessenger.Default.Send(new SettingsChangedMessage());
    }
}

internal sealed class SettingsConfig
{
    public bool AutoStart;
    public bool StartMinimized;
    public bool EnableDiscordPresence = true;
    public bool EnableEpisodeNotifications = true;
    public bool UseBuiltInDownloader = true;
    public string? EpisodesFolder;
    public string? PreferredVideoPlayerPath;
}

internal sealed class SettingsChangedMessage { }

internal sealed class CacheClearedMessage { }