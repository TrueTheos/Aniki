using Aniki.Services.Anime;
using Aniki.Services.Auth;

namespace Aniki.ViewModels;

internal sealed partial class DownloadedViewModel
{
    private readonly List<AnimeGroup> _streamResults = [];

    [ObservableProperty] public partial bool IsSearchingStream { get; set; }

    [RelayCommand]
    private Task PlayNext(AnimeGroup group)
    {
        if (group.PlayTarget is { } file)
        {
            LaunchEpisode(file);
            return Task.CompletedTask;
        }

        return group.NextEpisode is { } next ? StreamEpisodeAsync(group, next) : Task.CompletedTask;
    }

    [RelayCommand]
    private Task StreamNext(AnimeGroup group) =>
        (group.PlayTarget?.EpisodeNumber ?? group.NextEpisode) is { } number ? StreamEpisodeAsync(group, number) : Task.CompletedTask;

    [RelayCommand]
    private Task PlayChip(EpisodeChip? chip)
    {
        if (chip?.File == null) return StreamChip(chip);
        LaunchEpisode(chip.File);
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task StreamChip(EpisodeChip? chip) =>
        chip == null ? Task.CompletedTask : StreamEpisodeAsync(chip.Group, chip.Number);

    private async Task StreamEpisodeAsync(AnimeGroup group, int number)
    {
        if (group.IsStreamBusy) return;
        group.IsStreamBusy = true;
        group.StreamStatus = $"Resolving stream for episode {number}...";
        try
        {
            group.StreamUrl ??= await FindStreamUrlAsync(group).ConfigureAwait(true);
            if (group.StreamUrl == null)
            {
                group.StreamStatus = "Couldn't match this show on the streaming source. Press Enter in the search box to pick it yourself.";
                return;
            }

            List<AniDbEpisode> episodes = await _scraper.GetEpisodesAsync(group.StreamUrl).ConfigureAwait(true);
            AniDbEpisode? episode = episodes.FirstOrDefault(e => e.Number == number);
            if (episode == null)
            {
                group.StreamStatus = $"Episode {number} isn't on the streaming source yet.";
                return;
            }

            string url = await _scraper.GetVideoUrlAsync(episode.Url).ConfigureAwait(true);
            Play(url, group.Title, group.MalId, number);
            group.StreamStatus = null;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            group.StreamStatus = "The stream server may be having issues, so this episode might not play. Try again later.";
        }
        finally
        {
            group.IsStreamBusy = false;
        }
    }

    private async Task<string?> FindStreamUrlAsync(AnimeGroup group)
    {
        List<AniDbSearchResult> results = await _scraper.SearchAnimeAsync(group.Title).ConfigureAwait(true);
        bool idsAreMal = AnimeService.CurrentProviderType == ILoginProvider.ProviderType.Mal;
        AniDbSearchResult? match = results.FirstOrDefault(x => idsAreMal && x.MalId == group.MalId)
            ?? results.FirstOrDefault(x => SameTitle(x.Title, group.Title));
        return match?.Url;
    }

    [RelayCommand]
    private async Task SearchStreaming()
    {
        string query = SearchText.Trim();
        if (query.Length == 0 || IsSearchingStream) return;

        IsSearchingStream = true;
        try
        {
            List<AniDbSearchResult> results = await _scraper.SearchAnimeAsync(query).ConfigureAwait(true);
            List<(AniDbSearchResult Result, int Id)> resolved = [];
            foreach (AniDbSearchResult result in results)
                resolved.Add((result, await ResolveIdAsync(result).ConfigureAwait(true)));
            if (query != SearchText.Trim()) return;

            ClearStreamResults();
            foreach ((AniDbSearchResult result, int id) in resolved)
            {
                AnimeGroup? group = id > 0 ? AnimeGroups.FirstOrDefault(g => g.MalId == id) : null;
                if (group == null)
                {
                    group = new AnimeGroup(result.Title, result.Banner, [], result.Episodes, 0, id, _animeService)
                    {
                        IsStreamResult = true,
                        ReleasedEpisodes = result.Episodes
                    };
                    if (id > 0 && AnimeService.IsLoggedIn) _ = LoadWatchedAsync(group);
                }

                group.StreamUrl = result.Url;
                _streamResults.Add(group);
            }

            ApplyFiltersAndSort();
            if (results.Count == 0)
                _ = ToastService.Show("No streaming results. The streaming source may be unavailable right now.", 4000);
        }
        finally
        {
            IsSearchingStream = false;
        }
    }

    private async Task<int> ResolveIdAsync(AniDbSearchResult result)
    {
        if (result.MalId is not { } malId) return 0;
        try
        {
            return await _animeService.GetIdFromMalIdAsync(malId).ConfigureAwait(true) ?? 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            return 0;
        }
    }

    private async Task LoadWatchedAsync(AnimeGroup group)
    {
        try
        {
            AnimeDetails? details = await _animeService.GetFieldsAsync(group.MalId, fields: AnimeField.MyListStatus).ConfigureAwait(true);
            group.WatchedEpisodes = details?.UserStatus?.EpisodesWatched ?? 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
    }

    private void ClearStreamResults()
    {
        foreach (AnimeGroup group in _streamResults.Where(g => g.IsStreamResult))
            group.Unsubscribe();
        _streamResults.Clear();
    }

    public async Task GoToAnime(int animeId, string title)
    {
        SelectedFilter = Filters[0];
        SearchText = title;
        AnimeGroup? group = AnimeGroups.FirstOrDefault(g => g.MalId == animeId);
        if (group == null)
        {
            await SearchStreamingCommand.ExecuteAsync(null).ConfigureAwait(true);
            group = _streamResults.FirstOrDefault(g => g.MalId == animeId)
                ?? _streamResults.FirstOrDefault(g => SameTitle(g.Title, title));
        }

        if (group != null) ExpandedGroup = group;
    }

    private static bool SameTitle(string? a, string? b) =>
        string.Equals(NormalizeTitle(a), NormalizeTitle(b), StringComparison.OrdinalIgnoreCase);

    private static string NormalizeTitle(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        return string.Join(' ', value
            .Replace("-", " ", StringComparison.Ordinal)
            .Replace(":", " ", StringComparison.Ordinal)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
