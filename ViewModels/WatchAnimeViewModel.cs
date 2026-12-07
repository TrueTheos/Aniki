namespace Aniki.ViewModels;

internal sealed class WatchAnimeViewModel : ViewModelBase
{
    public DownloadedViewModel DownloadedViewModel { get; }

    public WatchAnimeViewModel(DownloadedViewModel downloadedViewModel)
    {
        DownloadedViewModel = downloadedViewModel;
    }

    public override Task Enter() => DownloadedViewModel.Enter();
}