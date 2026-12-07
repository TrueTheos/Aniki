using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace Aniki.Views;

internal sealed partial class DownloadedView : UserControl
{
    private readonly DownloadedViewModel _viewModel;
    
    public DownloadedView()
    {
        InitializeComponent();
        
        _viewModel = DependencyInjection.Instance.ServiceProvider!.GetRequiredService<DownloadedViewModel>();
    }

    private void OnChipMenuClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { DataContext: EpisodeChip chip, Tag: string action }) return;
        switch (action)
        {
            case "play": _viewModel.LaunchEpisodeCommand.Execute(chip.File); break;
            case "stream": _viewModel.StreamChipCommand.Execute(chip); break;
            case "download": _viewModel.DownloadChipCommand.Execute(chip); break;
            case "delete": _viewModel.DeleteEpisodeCommand.Execute(chip.File); break;
        }
    }

    private void OnCardMenuClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { DataContext: AnimeGroup anime, Tag: string action }) return;
        switch (action)
        {
            case "stream": _viewModel.StreamChipCommand.Execute(anime.SelectedChip); break;
            case "download": _viewModel.DownloadChipCommand.Execute(anime.SelectedChip); break;
            case "details": _viewModel.OpenAnimeDetailsCommand.Execute(anime.MalId); break;
        }
    }
    
    private void OnCardTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Visual source && source.FindAncestorOfType<Button>(true) != null)
            return;

        if (sender is Control { DataContext: AnimeGroup anime })
            _viewModel.ToggleExpandedCommand.Execute(anime);
    }

    private void OnCardPointerEntered(object? sender, PointerEventArgs e)
    {
        if (sender is Control card)
            _ = TipService.Show("watch-episode-pick", "Pick an episode number, then press the button on the right to watch it. Right-click a number to stream, download or delete. Click the card again to close it.", card);
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        if (_viewModel.SearchStreamingCommand.CanExecute(null))
        {
            _viewModel.SearchStreamingCommand.Execute(null);
            e.Handled = true;
        }
    }
}
