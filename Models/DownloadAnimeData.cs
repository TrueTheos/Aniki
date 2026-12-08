using System.Collections.ObjectModel;
using Aniki.Services.Anime;

namespace Aniki.Models;

internal sealed partial class AnimeGroup : ObservableObject
{
    private const int RANGE_SIZE = 50;

    public string Title { get; }
    public string? ThumbnailUrl { get; }
    public ObservableCollection<DownloadedEpisode> Episodes { get; }
    public int MaxEpisodes { get; }
    [ObservableProperty] public partial int WatchedEpisodes { get; set; }
    public int MalId { get; }
    public bool HasId => MalId > 0;
    private readonly IAnimeService _animeService;

    public bool IsStreamResult { get; init; }
    public string? StreamUrl { get; set; }
    [ObservableProperty] public partial string? StreamStatus { get; set; }
    [ObservableProperty] public partial bool IsStreamBusy { get; set; }

    public string EpisodesProgressShort => $"{WatchedEpisodes} / {(MaxEpisodes == 0 ? "?" : $"{MaxEpisodes}")}";
    public string EpisodesProgressText => $"{EpisodesProgressShort} watched";

    public int ProgressMaximum => MaxEpisodes > 0 ? MaxEpisodes : Math.Max(ReleasedEpisodes, WatchedEpisodes) + 1;

    public int OnDiskCount => Episodes.Count;
    public bool HasOnDisk => Episodes.Count > 0;

    [ObservableProperty] public partial int ReleasedEpisodes { get; set; }

    [ObservableProperty] public partial bool IsAiring { get; set; }

    public int UnseenReleasedCount => Math.Max(0, ReleasedEpisodes - WatchedEpisodes);
    public bool HasUnseenReleased => UnseenReleasedCount > 0;

    [ObservableProperty] public partial bool IsNewSinceLastOpen { get; set; }

    public bool HasNewEpisode => IsNewSinceLastOpen && HasUnseenReleased;

    public string ProgressTip => HasUnseenReleased
        ? $"{EpisodesProgressText} · {UnseenReleasedCount} aired and not watched yet"
        : EpisodesProgressText;

    public int? NextEpisodeToDownload
    {
        get
        {
            int highestOnDisk = Episodes.Count > 0 ? Episodes.Max(ep => ep.EpisodeNumber) : 0;
            int nextEp = Math.Max(WatchedEpisodes, highestOnDisk) + 1;
            if (MaxEpisodes > 0 && nextEp > MaxEpisodes) return null;
            return nextEp;
        }
    }

    public bool CanDownloadNext =>
        HasId &&
        NextEpisodeToDownload.HasValue &&
        ReleasedEpisodes > 0 &&
        NextEpisodeToDownload.Value <= ReleasedEpisodes;

    public string NextEpisodeToDownloadText => NextEpisodeToDownload.HasValue ? $"Download Ep {NextEpisodeToDownload}" : "";

    public int? NextEpisode
    {
        get
        {
            int next = WatchedEpisodes + 1;
            if (MaxEpisodes > 0 && next > MaxEpisodes) return null;
            if (ReleasedEpisodes > 0 && next > ReleasedEpisodes) return null;
            return next;
        }
    }

    public bool IsCaughtUp => NextEpisode == null;

    public DownloadedEpisode? PlayTarget =>
        Episodes.FirstOrDefault(ep => ep.EpisodeNumber == NextEpisode)
        ?? (AnimeService.IsLoggedIn ? null : Episodes.FirstOrDefault());

    public bool IsPlayTargetOnDisk => PlayTarget != null;
    public bool HasPrimaryAction => PlayTarget != null || NextEpisode != null;
    public string PlayNextText => PlayTarget is { } ep ? $"Play Ep {ep.EpisodeNumber}" : $"Stream Ep {NextEpisode}";
    public string NextUpText => $"Episode {PlayTarget?.EpisodeNumber ?? NextEpisode}";
    public bool HasMoreActions => HasId || SelectedChip?.OnDisk == true;

    [ObservableProperty] private bool _isExpanded;

    public IReadOnlyList<EpisodeRange> EpisodeRanges { get; private set; } = [];
    public bool HasMultipleRanges => EpisodeRanges.Count > 1;
    public IReadOnlyList<EpisodeChip> VisibleChips { get; private set; } = [];
    [ObservableProperty] public partial EpisodeRange? SelectedRange { get; set; }

    [ObservableProperty] public partial EpisodeChip? SelectedChip { get; set; }
    private int? _selectedNumber;

    private bool _rebuildingChips;

    public AnimeGroup(string title, string? thumbnailUrl, ObservableCollection<DownloadedEpisode> episodes,
        int maxEp, int watchedEp, int malId, IAnimeService animeService)
    {
        Title = title;
        ThumbnailUrl = thumbnailUrl;
        Episodes = episodes;
        Episodes.CollectionChanged += (_, _) => OnEpisodesCollectionChanged();
        MaxEpisodes = maxEp;
        MalId = malId;
        _animeService = animeService;
        WatchedEpisodes = watchedEp;

        if (HasId)
            animeService.SubscribeToFieldChange(MalId, OnEpisodesCompletedCollectionChanged, AnimeField.MyListStatus);
        UpdateEpisodes();
    }

    public void Unsubscribe()
    {
        if (HasId)
            _animeService.UnsubscribeFromFieldChange(MalId, OnEpisodesCompletedCollectionChanged, AnimeField.MyListStatus);
    }

    private void OnEpisodesCollectionChanged()
    {
        UpdateEpisodes();
        NotifyComputedProperties();
    }

    private void UpdateEpisodes()
    {
        foreach (DownloadedEpisode ep in Episodes)
            ep.Watched = ep.EpisodeNumber <= WatchedEpisodes;
    }

    private void NotifyComputedProperties()
    {
        OnPropertyChanged(nameof(OnDiskCount));
        OnPropertyChanged(nameof(HasOnDisk));
        OnPropertyChanged(nameof(NextEpisodeToDownload));
        OnPropertyChanged(nameof(CanDownloadNext));
        OnPropertyChanged(nameof(NextEpisodeToDownloadText));
        OnPropertyChanged(nameof(HasNewEpisode));
        OnPropertyChanged(nameof(UnseenReleasedCount));
        OnPropertyChanged(nameof(HasUnseenReleased));
        OnPropertyChanged(nameof(ProgressTip));
        OnPropertyChanged(nameof(NextEpisode));
        OnPropertyChanged(nameof(IsCaughtUp));
        OnPropertyChanged(nameof(PlayTarget));
        OnPropertyChanged(nameof(IsPlayTargetOnDisk));
        OnPropertyChanged(nameof(HasPrimaryAction));
        OnPropertyChanged(nameof(PlayNextText));
        OnPropertyChanged(nameof(HasMoreActions));
        OnPropertyChanged(nameof(NextUpText));
        OnPropertyChanged(nameof(ProgressMaximum));
        RebuildChips();
    }

    partial void OnWatchedEpisodesChanged(int value)
    {
        _selectedNumber = null;
        UpdateEpisodes();
        NotifyComputedProperties();
        OnPropertyChanged(nameof(EpisodesProgressText));
        OnPropertyChanged(nameof(EpisodesProgressShort));
    }

    partial void OnReleasedEpisodesChanged(int value) => NotifyComputedProperties();
    partial void OnIsNewSinceLastOpenChanged(bool value) => OnPropertyChanged(nameof(HasNewEpisode));
    partial void OnIsExpandedChanged(bool value) => RebuildChips();
    partial void OnSelectedRangeChanged(EpisodeRange? value) => RebuildChips();

    partial void OnSelectedChipChanged(EpisodeChip? value)
    {
        if (value != null) _selectedNumber = value.Number;
        OnPropertyChanged(nameof(HasMoreActions));
    }

    private void RebuildChips()
    {
        if (_rebuildingChips) return;
        if (!IsExpanded)
        {
            _selectedNumber = null;
            if (VisibleChips.Count == 0) return;
            VisibleChips = [];
            OnPropertyChanged(nameof(VisibleChips));
            return;
        }

        _rebuildingChips = true;
        try
        {
            int count = MaxEpisodes > 0 ? MaxEpisodes : Math.Max(ReleasedEpisodes, WatchedEpisodes + 1);
            List<int> numbers = Enumerable.Range(1, count).Union(Episodes.Select(ep => ep.EpisodeNumber)).Order().ToList();
            List<EpisodeRange> ranges = numbers.Chunk(RANGE_SIZE).Select(c => new EpisodeRange(c[0], c[^1])).ToList();
            int target = _selectedNumber ?? NextEpisode ?? numbers[0];

            if (!ranges.SequenceEqual(EpisodeRanges))
            {
                EpisodeRanges = ranges;
                OnPropertyChanged(nameof(EpisodeRanges));
                OnPropertyChanged(nameof(HasMultipleRanges));
            }

            EpisodeRange range = SelectedRange is { } current && ranges.Contains(current)
                ? current
                : ranges.FirstOrDefault(r => r.Start <= target && target <= r.End) ?? ranges[0];
            SelectedRange = range;

            VisibleChips = numbers
                .Where(n => n >= range.Start && n <= range.End)
                .Select(n => new EpisodeChip(this, n, Episodes.FirstOrDefault(ep => ep.EpisodeNumber == n),
                    n <= WatchedEpisodes, ReleasedEpisodes == 0 || n <= ReleasedEpisodes))
                .ToList();
            OnPropertyChanged(nameof(VisibleChips));
            SelectedChip = VisibleChips.FirstOrDefault(c => c.Number == target) ?? VisibleChips[0];
        }
        finally
        {
            _rebuildingChips = false;
        }
    }

    private void OnEpisodesCompletedCollectionChanged(AnimeDetails e) =>
        WatchedEpisodes = e.UserStatus?.EpisodesWatched ?? 0;
}

internal sealed record EpisodeRange(int Start, int End)
{
    public string Label => Start == End ? $"Episode {Start}" : $"Episodes {Start}-{End}";
}

internal sealed class EpisodeChip(AnimeGroup group, int number, DownloadedEpisode? file, bool watched, bool aired)
{
    public AnimeGroup Group { get; } = group;
    public int Number { get; } = number;
    public DownloadedEpisode? File { get; } = file;
    public bool Watched { get; } = watched;
    public bool Aired { get; } = aired;

    public bool OnDisk => File != null;
    public bool CanDownload => File == null && Group.HasId;
    public string Title => $"Episode {Number}";
    public string Status => OnDisk ? "Downloaded" : Aired ? "Not downloaded" : "Not aired yet";
    public string ActionText => OnDisk ? $"Play Ep {Number}" : $"Stream Ep {Number}";
    public string DownloadText => $"Download Ep {Number}";

    public override string ToString() => Title;
}

internal sealed partial class WatchFilter(string label, Func<AnimeGroup, bool> matches) : ObservableObject
{
    public string Label { get; } = label;
    public Func<AnimeGroup, bool> Matches { get; } = matches;
    [ObservableProperty] public partial int Count { get; set; }

    public override string ToString() => Label;
}

internal sealed partial class DownloadedEpisode : ObservableObject
{
    public string FilePath { get; }
    public int EpisodeNumber { get; }
    public int Season { get; }
    public string AnimeTitle { get; }
    public int Id { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsUnwatched))]
    private bool _watched;

    public bool IsUnwatched => !Watched;

    public DownloadedEpisode(string filePath, int episodeNumber, string animeTitle, int id, int season)
    {
        FilePath = filePath;
        EpisodeNumber = episodeNumber;
        AnimeTitle = animeTitle;
        Id = id;
        Season = season;
    }
}
