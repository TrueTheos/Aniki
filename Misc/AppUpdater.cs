using Aniki.Services.Interfaces;
using Velopack;
using Velopack.Sources;

namespace Aniki.Misc;

internal sealed partial class AppUpdater : ObservableObject
{
    public static AppUpdater Instance { get; } = new();

    [ObservableProperty] public partial bool IsUpdateReady { get; set; }

    private static UpdateManager CreateManager() =>
        new(new GithubSource("https://github.com/TrueTheos/Aniki", null, false));

    public async Task DownloadAsync()
    {
        try
        {
            UpdateManager mgr = CreateManager();
            if (!mgr.IsInstalled)
                return;

            if (mgr.UpdatePendingRestart != null)
            {
                IsUpdateReady = true;
                return;
            }

            UpdateInfo? update = await mgr.CheckForUpdatesAsync().ConfigureAwait(true);
            if (update == null)
                return;

            if (mgr.CurrentVersion is { } current && update.TargetFullRelease.Version <= current)
                return;

            await mgr.DownloadUpdatesAsync(update).ConfigureAwait(true);
            IsUpdateReady = true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Update check failed: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task RestartToUpdate()
    {
        try
        {
            UpdateManager mgr = CreateManager();
            if (mgr.UpdatePendingRestart is not { } pending)
                return;

            IsUpdateReady = false;
            await DependencyInjection.Instance.ServiceProvider!.GetRequiredService<ISaveService>().SaveAllCaches().ConfigureAwait(true);
            mgr.ApplyUpdatesAndRestart(pending);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Restart to update failed: {ex.Message}");
        }
    }

    public static void ApplyPendingOnExit()
    {
        try
        {
            UpdateManager mgr = CreateManager();
            if (mgr.IsInstalled && mgr.UpdatePendingRestart is { } pending)
                mgr.WaitExitThenApplyUpdates(pending, silent: true, restart: false);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Applying update failed: {ex.Message}");
        }
    }
}
